using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Practice;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

// Sight-read on practice mode's screen: its front, the look counted down on Play, the run the look's end starts (only on a piano),
// and what a passage counts for: once, the first time it's played.
public class SightReadTests
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    // The look's end starts the run by itself, but not with nothing to play on: the bar says why, and Play stays, no longer
    // counting, for once the piano's in. Plugged in, nothing starts until Play is pressed.
    [Fact]
    public async Task TheLookRunningOutWithNoPianoStartsNothingSaysWhyAndKeepsPlay()
    {
        var piano = new TestPiano();
        await using var host = new ComponentHost(keyboard: piano);
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = 1;
        var view = host.Context.Render<SightRead>();
        await OpenAPassage(view);

        view.WaitForElement(".play-bar .play-why[role=status]", TimeSpan.FromSeconds(8));
        view.WaitForAssertion(() =>
        {
            Assert.Single(view.FindAll(".play-start"));
            Assert.Empty(view.FindAll("[data-explain=stop]"));
            Assert.Empty(view.FindAll(".play-start-soon"));
        });

        piano.Plug();
        await Task.Delay(1000, Xunit.TestContext.Current.CancellationToken);
        Assert.Single(view.FindAll(".play-start:enabled"));
        Assert.Empty(view.FindAll("[data-explain=stop]"));
    }

    // With the piano in, the look's end still starts the run by itself: its count-in, with Stop to end it.
    [Fact]
    public async Task TheLookRunningOutWithThePianoInStillStartsTheRunByItself()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = 1;
        var view = host.Context.Render<SightRead>();
        await OpenAPassage(view);

        view.WaitForAssertion(() =>
        {
            Assert.Single(view.FindAll("[data-explain=stop]"));
            Assert.Empty(view.FindAll(".play-start"));
        }, TimeSpan.FromSeconds(8));
    }

    // The look is counted down on Play itself ("Play in 30s"), the key filling as it goes, so nothing else on the bar moves for
    // it; with no limit set (Until I start), Play says Play and nothing counts.
    [Theory]
    [InlineData(30)]
    [InlineData(0)]
    public async Task TheLookCountsDownOnPlayAndWithNoLimitPlayJustWaits(int seconds)
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = seconds;
        var view = host.Context.Render<SightRead>();
        await OpenAPassage(view);

        if (seconds == 0)
        {
            await Task.Delay(3500, Xunit.TestContext.Current.CancellationToken);
            Assert.Equal("Play", view.Find(".play-start").TextContent.Trim());
            Assert.Empty(view.FindAll(".play-start-soon"));
            Assert.Empty(view.FindAll("[data-explain=stop]"));
            return;
        }

        var play = view.WaitForElement(".play-start.play-start-soon", TimeSpan.FromSeconds(8));
        Assert.Matches(@"^Play\s+in \d+s$", play.TextContent.Trim());
        Assert.StartsWith("--start-wait:", play.GetAttribute("style"));
        // The look's own key in the choices says what it's set to.
        await view.Find(".choice-change").ClickAsync(new MouseEventArgs());
        Assert.Equal("true", view.WaitForElement(".change-panel [data-look=\"30\"]").GetAttribute("aria-pressed"));
    }

    // The owner, 15 November: a new Prima assumes level 1 and opens Sight-read on its usual screen, the level with − and +, New
    // passage and Find my level beside it; no first-time screen, no Start at level 1. Opening it keeps nothing. The owner, 31
    // December: the level said once, on one panel.
    [Fact]
    public async Task ANewPrimaOpensSightReadOnItsNormalScreenAtLevelOne()
    {
        await using var host = new ComponentHost();
        var view = host.Context.Render<SightRead>();

        view.WaitForElement(".reading-choices");
        Assert.Equal("1", Assert.Single(view.FindAll(".reading .control-value")).TextContent);
        var levels = view.FindAll(".reading-level button");
        Assert.True(levels[0].HasAttribute("disabled"));
        Assert.False(levels[1].HasAttribute("disabled"));
        var keys = view.FindAll(".control-row-play button");
        Assert.Equal(2, keys.Count);
        Assert.Contains("mu-primary", keys[0].ClassList);
        Assert.Null(await host.Store.GetTrackAsync<ReadingState>("reading"));

        // New passage reads one at level 1, on practice mode's screen: its card says the level, with Change for the choices.
        await keys[0].ClickAsync(new MouseEventArgs());
        Assert.Equal("Level 1", view.WaitForElement(".play-foot .choice-fact").TextContent);
        Assert.Single(view.FindAll(".play-foot .choice-change"));
        Assert.Equal(ReadingState.Start.Tempo, view.FindComponent<PlayAlong>().Instance.Tempo);
    }

    // A passage counts the first time it's played: that run is kept as a passage read and moves the reading on. From then its way
    // on is the screen's main key (the piano's C sharp), Play says Again (the D sharp), and playing it again is kept as practice.
    [Fact]
    public async Task APassageCountsTheFirstTimeItsPlayedAndAgainIsPractice()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true), clock: new SetClock());
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = 0;
        var view = host.Context.Render<SightRead>();
        await OpenAPassage(view);
        Assert.Equal("off", view.Find(".play-foot [data-action=next-passage]").GetAttribute("data-piano"));
        Assert.Equal("go", view.Find(".play-start").GetAttribute("data-piano"));

        await PlayItThrough(view, host);
        view.WaitForAssertion(() => Assert.Equal("go", view.Find(".play-foot [data-action=next-passage]").GetAttribute("data-piano")));
        var play = view.WaitForElement(".play-start");
        Assert.Equal(("Again", "again"), (play.TextContent.Trim(), play.GetAttribute("data-piano")));
        var read = Assert.Single(await host.Store.GetAttemptsAsync(Today, "passage"));
        Assert.Equal((1, 1.0), (read.Level, read.Headline));
        Assert.NotNull(await host.Store.GetTrackAsync<ReadingState>("reading"));
        // The review gives no tempo to go again at: the next passage's follows this one.
        Assert.Empty(view.FindAll(".summary [data-action=again]"));
        Assert.DoesNotContain("notch faster", view.Find(".summary").TextContent);

        await PlayItThrough(view, host);
        view.WaitForAssertion(() => Assert.Contains("For practice", view.Find(".host-note").TextContent));
        Assert.Single(await host.Store.GetAttemptsAsync(Today, "passage"));
        Assert.Single(await host.Store.GetAttemptsAsync(Today, "again"));
    }

    // A run to its end with nothing played (the look ran out with nobody at the piano) is no reading: it isn't counted, the level
    // stays, and the passage is still to read.
    [Fact]
    public async Task ARunWithNothingPlayedLeavesThePassageUnread()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true), clock: new SetClock());
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = 0;
        var view = host.Context.Render<SightRead>();
        await OpenAPassage(view);

        await view.WaitForElement(".play-start:enabled").ClickAsync(new MouseEventArgs());
        var run = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
        await view.InvokeAsync(() => run.Perform([]));

        view.WaitForAssertion(() => Assert.Contains("still unread", view.Find(".host-note").TextContent));
        Assert.Empty(await host.Store.GetAttemptsAsync(Today, "passage"));
        Assert.Null(await host.Store.GetTrackAsync<ReadingState>("reading"));
        var play = view.WaitForElement(".play-start");
        Assert.Equal(("Play", "go"), (play.TextContent.Trim(), play.GetAttribute("data-piano")));
    }

    // The first screen's main key: a passage, on practice mode's screen with Play in its bar.
    private static async Task OpenAPassage(IRenderedComponent<SightRead> view)
    {
        await view.WaitForElement(".control-row-play .mu-primary").ClickAsync(new MouseEventArgs());
        view.WaitForElement(".play-start");
    }

    // Play, and every note of the passage on its beat.
    private static async Task PlayItThrough(IRenderedComponent<SightRead> view, ComponentHost host)
    {
        await view.WaitForElement(".play-start:enabled").ClickAsync(new MouseEventArgs());
        var run = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
        var notes = run.Expected.Select(n => new PlayedNote(n.Midi, run.TimeAt(n.Beat), run.TimeAt(n.Beat + n.Beats), 80)).ToList();
        await view.InvokeAsync(() => run.Perform(notes));
        view.WaitForElement(".summary");
    }
}
