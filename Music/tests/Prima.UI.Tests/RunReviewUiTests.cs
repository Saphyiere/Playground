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
/// The Library player's review and history on the exercise and technique screens.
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
    public async Task A_left_hand_scale_keeps_the_players_timing_and_its_own_crossing_measures()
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
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var bar = view.FindComponent<PlayAlong>();
        view.WaitForAssertion(() => Assert.True(bar.Instance.Mode == PlayMode.InTime && bar.Instance.Music is not null));

        await view.InvokeAsync(() => bar.Instance.Start());
        await view.InvokeAsync(() => player.Perform(new(Right: 1, Lean: 0, Spread: 2, Hold: 1.08)));

        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlaySummary>().Instance.Outcome?.InTime));
        Assert.Empty(view.FindAll(".summary-words li"));

        await view.Find(".sum-more").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.NotEmpty(view.FindAll(".summary-words li")));
        await Eventually(async () => Assert.Single(await host.Store.GetPieceRunsAsync("drill-scales")));
        var attempt = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "scale"));
        using var evidence = System.Text.Json.JsonDocument.Parse(attempt.Measures);
        var technique = evidence.RootElement.GetProperty("technique");
        Assert.Equal(System.Text.Json.JsonValueKind.Null, technique.GetProperty("right").ValueKind);
        Assert.True(technique.GetProperty("left").GetProperty("CrossingMs").TryGetDouble(out _));
        Assert.True(evidence.RootElement.GetProperty("inTime").TryGetDouble(out _));
        var run = Assert.Single(await host.Store.GetPieceRunsAsync("drill-scales")).Run;
        Assert.True(run.InTime);
        Assert.Equal(view.FindComponent<Sheet>().Instance.Mei, await host.Store.GetRunScoreAsync(run.ScoreRevision!));
    }

    [Fact]
    public async Task A_scales_first_run_at_your_own_pace_leads_on_to_in_time()
    {
        var piano = new TestPiano(plugged: true);
        await using var host = new ComponentHost(keyboard: piano);
        await host.Store.SaveTrackAsync("technique-choice:scales", new TechniqueChoice(new Prima.Core.Music.Key(0), ScaleKind.Major, 1, HandUse.Right, 1));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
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

        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlaySummary>().Instance.Outcome?.Wait));
        view.WaitForAssertion(() => Assert.Equal(PlayMode.InTime, bar.Instance.Mode));
        Assert.Equal(Math.Round(60_000d / (330 * 2) * 0.85), bar.Instance.Tempo);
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
