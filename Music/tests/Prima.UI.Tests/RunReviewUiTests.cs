using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Practice;
using Prima.UI.Components;
using Prima.UI.Host;
using Prima.UI.Pages;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

/// <summary>
/// A run's review on the exercise and scale screens: what you did and next time, in two lines; the rest under Show details, and a
/// hand named only when both played.
/// </summary>
public class RunReviewUiTests
{
    // An exercise's screen is practice mode: its run is reviewed and kept as its piece's is, a piece's history and all.
    [Fact]
    public async Task An_exercises_run_is_reviewed_and_kept_as_its_pieces()
    {
        var clock = new StopwatchClock();
        var piano = new StandInKeyboard(clock);
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var player = new StandInPlayer(piano, host.Context.Services.GetRequiredService<SessionRegistry>(), clock);
        player.Plug(true);
        await host.Store.SaveTrackAsync("exercise:five", new ExerciseChoice(0, false, HandUse.Right, 72));
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance is { Mode: PlayMode.InTime, Music: not null }));
        var bar = view.FindComponent<PlayAlong>();

        // Every note right, on the beat, each key held into the next.
        await view.InvokeAsync(() => bar.Instance.Start());
        await view.InvokeAsync(() => player.Perform(new(Right: 1, Lean: 0, Spread: 2, Hold: 1.05)));

        // The review shows first and the run is kept just after it: on a slow machine the read can come in between.
        view.WaitForElement(".summary");
        await Eventually(async () => Assert.Single(await host.Store.GetPieceRunsAsync("exercise-five")));
    }

    [Fact]
    public async Task A_scale_with_one_hand_never_names_it_not_even_in_the_details()
    {
        var clock = new StopwatchClock();
        var piano = new StandInKeyboard(clock);
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var player = new StandInPlayer(piano, host.Context.Services.GetRequiredService<SessionRegistry>(), clock);
        player.Plug(true);
        // C major, one octave, the left hand, with a tempo: it opens In time.
        var choice = new TechniqueChoice(new Prima.Core.Music.Key(0), ScaleKind.Major, 1, HandUse.Left, 1);
        await host.Store.SaveTrackAsync("technique-choice:scales", choice);
        await host.Store.SaveTrackAsync($"technique:scales:{choice.Item("scales").Id}:{HandUse.Left}", TechniqueState.New with { Tempo = 60 });
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        var bar = view.FindComponent<PlayAlong>();
        view.WaitForAssertion(() => Assert.True(bar.Instance.Mode == PlayMode.InTime && bar.Instance.Music is not null));

        await view.InvokeAsync(() => bar.Instance.Start());
        await view.InvokeAsync(() => player.Perform(new(Right: 1, Lean: 0, Spread: 2, Hold: 1.08)));

        view.WaitForElement(".review-did");
        Assert.Empty(view.FindAll(".summary-words li"));

        // Under Show details, the figures and a line on each, none of them naming the hand.
        await view.Find(".sum-more").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.NotEmpty(view.FindAll(".summary-words li")));
        Assert.All(view.FindAll(".summary-words li, .sum-point, .summary-figures .mu-readout").Select(e => e.TextContent), t => Assert.DoesNotContain("hand", t, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_scales_first_run_at_your_own_pace_leads_on_to_in_time()
    {
        var piano = new TestPiano(plugged: true);
        await using var host = new ComponentHost(keyboard: piano);
        await host.Store.SaveTrackAsync("technique-choice:scales", new TechniqueChoice(new Prima.Core.Music.Key(0), ScaleKind.Major, 1, HandUse.Right, 1));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        var bar = view.FindComponent<PlayAlong>();
        view.WaitForAssertion(() => Assert.True(bar.Instance.Mode == PlayMode.WaitForMe && bar.Instance.Music is not null));

        // Each note right, a third of a second apart.
        await view.InvokeAsync(() => bar.Instance.Start());
        var at = 1_000_000_000L;
        foreach (var note in bar.Instance.Music!.Notes.OrderBy(n => n.Tick))
        {
            piano.Play(note.Midi, at);
            piano.Release(note.Midi, at + 250_000_000);
            at += 330_000_000;
        }

        view.WaitForElement(".review-did");
        Assert.Equal(PlayMode.InTime, bar.Instance.Mode);
    }

    // A check that waits for something kept in the background, for up to five seconds.
    private static async Task Eventually(Func<Task> check)
    {
        for (var i = 0; ; i++)
        {
            try
            {
                await check();
                return;
            }
            catch (Exception) when (i < 100)
            {
                await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);
            }
        }
    }
}
