using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Practice;
using Prima.UI.Pages;

namespace Prima.UI.Tests;

// Sight-read's look and its run: the run starts only on a piano, and the page goes on to it only once the play bar has started it.
public class SightReadTests
{
    // The look's end starts the run by itself, but not with nothing to play on: the bar says why, and the look and its Start stay,
    // for once the piano's in. Plugged in, nothing starts until Start is pressed.
    [Fact]
    public async Task TheLookRunningOutWithNoPianoStartsNothingSaysWhyAndKeepsTheLookAndStart()
    {
        var piano = new TestPiano();
        await using var host = new ComponentHost(keyboard: piano);
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = 1;
        var view = host.Context.Render<SightRead>();
        await OpenAPassage(view);

        view.WaitForElement(".play-bar .play-why[role=status]", TimeSpan.FromSeconds(5));
        Assert.Single(view.FindAll(".play-start"));
        Assert.Empty(view.FindAll("[data-explain=stop]"));
        Assert.Single(view.FindAll(".reading-look"));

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
            Assert.Empty(view.FindAll(".reading-look"));
        }, TimeSpan.FromSeconds(5));
    }

    // The owner, 15 November: a new Prima assumes level 1 and opens Sight-read on its usual screen, the level with − and +, ▶ for a
    // new passage and Find my level beside it; no first-time screen, no Start at level 1. Opening it keeps nothing.
    [Fact]
    public async Task ANewPrimaOpensSightReadOnItsNormalScreenAtLevelOne()
    {
        await using var host = new ComponentHost();
        var view = host.Context.Render<SightRead>();

        view.WaitForElement(".reading-start");
        Assert.Equal("1", view.Find(".control-row .control-value").TextContent);
        var levels = view.FindAll(".choice-panel .control-row-wide button");
        Assert.True(levels[0].HasAttribute("disabled"));
        Assert.False(levels[1].HasAttribute("disabled"));
        var keys = view.FindAll(".control-row-play button");
        Assert.Equal(2, keys.Count);
        Assert.Contains("mu-primary", keys[0].ClassList);
        Assert.Null(await host.Store.GetTrackAsync<ReadingState>("reading"));

        // ▶ reads a passage at level 1.
        await keys[0].ClickAsync(new MouseEventArgs());
        Assert.Equal("1", view.WaitForElement(".play-foot .mu-readout-value").TextContent);
        Assert.Equal(ReadingState.Start.Tempo, view.FindComponent<Prima.UI.Components.PlayAlong>().Instance.Tempo);
    }

    // The first screen's main key: a passage, and its look with Start in the play bar.
    private static async Task OpenAPassage(IRenderedComponent<SightRead> view)
    {
        await view.WaitForElement(".control-row-play .mu-primary").ClickAsync(new MouseEventArgs());
        view.WaitForElement(".play-start");
    }
}
