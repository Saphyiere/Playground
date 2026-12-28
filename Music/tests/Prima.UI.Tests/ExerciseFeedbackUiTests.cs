using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Practice;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Host;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Storage;

namespace Prima.UI.Tests;

public class ExerciseFeedbackUiTests
{
    [Theory]
    [InlineData("pedal-changes")]
    [InlineData("detached")]
    public async Task Correct_keys_with_missing_pedal_or_long_staccato_do_not_offer_a_faster_replay(string id)
    {
        var clock = new StopwatchClock();
        var piano = new StandInKeyboard(clock);
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var player = new StandInPlayer(piano, host.Context.Services.GetRequiredService<SessionRegistry>(), clock);
        player.Plug(true);
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance is { Mode: PlayMode.InTime, Music: not null }));
        var bar = view.FindComponent<PlayAlong>().Instance;
        await view.InvokeAsync(() => bar.Start());
        await view.InvokeAsync(() => player.Perform(new(Right: 1, Lean: 0, Spread: 0, Hold: 0.95)));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlaySummary>().Instance.Outcome?.InTime));
        var result = view.FindComponent<PlaySummary>().Instance.Outcome!.InTime!;
        Assert.Equal(1, result.InTimeAccuracy);
        Assert.Equal(ReviewFocus.Marked, RunReviews.ExerciseGoal(result)?.Focus);
        Assert.Empty(view.FindAll("[data-action=again]"));
        await Eventually(async () =>
        {
            var run = Assert.Single(await host.Store.GetPieceRunsAsync("exercise-" + id)).Run;
            Assert.NotNull(run.ExerciseObservation);
            Assert.Null(QuickReview.Session([run], new PieceShape(1, 4, 60)).NextTempo);
            Assert.False(Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "piece")).Clean);
        });
    }

    [Theory]
    [InlineData("alberti")]
    [InlineData("waltz")]
    public async Task Single_staff_accompaniment_saves_the_only_sounding_hand(string id)
    {
        var clock = new StopwatchClock();
        var piano = new StandInKeyboard(clock);
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var player = new StandInPlayer(piano, host.Context.Services.GetRequiredService<SessionRegistry>(), clock);
        player.Plug(true);
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance is { Mode: PlayMode.InTime, Music: not null }));
        var bar = view.FindComponent<PlayAlong>().Instance;
        Assert.Equal(HandUse.Left, view.FindComponent<Piece>().Instance.HandsNow);
        await view.InvokeAsync(() => bar.Start());
        await view.InvokeAsync(() => player.Perform(new(Right: 1, Lean: 0, Spread: 0)));
        await Eventually(async () =>
        {
            var run = Assert.Single(await host.Store.GetPieceRunsAsync("exercise-" + id)).Run;
            Assert.Equal("left", run.Hands);
            using var measures = System.Text.Json.JsonDocument.Parse(Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "piece")).Measures);
            Assert.Equal("left", measures.RootElement.GetProperty("hands").GetString());
        });
    }

    [Fact]
    public async Task A_stopped_take_keeps_the_partial_score_but_the_following_run_compares_with_the_last_complete_one()
    {
        var clock = new SetClock();
        var piano = new TestPiano(true);
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var bar = view.FindComponent<PlayAlong>().Instance;
        for (var take = 1; take <= 3; ++take)
        {
            Assert.True(await view.InvokeAsync(() => bar.Start()));
            var run = registry.Current!;
            if (take == 2)
            {
                foreach (var note in run.Expected.Take(3))
                {
                    clock.NowNs = run.TimeAt(note.Beat);
                    var key = note.Beat == 0 ? note.Midi + 1 : note.Midi;
                    piano.Play(key, clock.NowNs);
                    clock.NowNs += 240_000_000;
                    piano.Release(key, clock.NowNs);
                }
            }
            else
            {
                run.Perform([.. run.Expected.Select(n => new PlayedNote(n.Midi, run.TimeAt(n.Beat), run.TimeAt(n.Beat + n.Beats), 70))]);
            }
            // Perform finishes the take synchronously. Wait for its save to finish too before starting the next one.
            await view.InvokeAsync(bar.StopAndSaveAsync);
            Assert.Equal(take, (await host.Store.GetPieceRunsAsync("exercise-five")).Count);
            view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlaySummary>().Instance.Outcome?.InTime));
        }
        var runs = await host.Store.GetPieceRunsAsync("exercise-five");
        Assert.Equal(2d / 3, Assert.Single(runs, x => x.Run.Stopped).Run.RightInTime);
        Assert.Equal(1, view.FindComponent<PlaySummary>().Instance.Previous);

        await view.InvokeAsync(() => bar.HandChanged.InvokeAsync(HandUse.Left));
        Assert.True(await view.InvokeAsync(() => bar.Start()));
        var left = registry.Current!;
        left.Perform([.. left.Expected.Select(n => new PlayedNote(n.Midi, left.TimeAt(n.Beat), left.TimeAt(n.Beat + n.Beats), 70))]);
        await view.InvokeAsync(bar.StopAndSaveAsync);
        Assert.Equal(4, (await host.Store.GetPieceRunsAsync("exercise-five")).Count);
        view.WaitForAssertion(() => Assert.Null(view.FindComponent<PlaySummary>().Instance.Previous));
    }

    [Fact]
    public async Task Old_attempts_keep_partial_evidence_but_only_completed_runs_contribute_a_clean_tempo()
    {
        await using var host = new ComponentHost();
        var previous = new AttemptRecord(0, DateTimeOffset.Now, DateOnly.FromDateTime(DateTime.Today), "piece", "in time",
            "exercise-alberti", null, 60, null, null, "[]", null, """{"hands":"both","right":35,"inTime":1}""", 1, true, null);
        await host.Store.AddAttemptAsync(previous);
        await host.Store.AddAttemptAsync(previous with { Tempo = 90, Measures = """{"hands":"both","right":2,"inTime":1,"stopped":true}""" });
        await host.Store.AddAttemptAsync(previous with { Tempo = 80, Measures = """{"hands":"both","right":12,"inTime":1,"complete":false}""" });
        var done = Assert.Single(await host.Store.GetDoneAsync("piece"));
        Assert.Equal(3, done.Times);
        Assert.Equal(60, done.CleanTempo);
        Assert.All(await host.Store.GetPieceRunsAsync(previous.SetId), r => Assert.Equal("left", r.Run.Hands));

        await host.Store.AddAttemptAsync(previous with { SetId = "exercise-pedal-changes", Measures = """{"hands":"both","right":2,"marks":{"right":["r0a","r0b"],"other":[]}}""" });
        await host.Store.AddAttemptAsync(previous with { SetId = "exercise-pedal-changes", Measures = """{"hands":"both","right":2,"marks":{"right":["r0a","l0b"],"other":[]}}""" });
        var pedal = await host.Store.GetPieceRunsAsync("exercise-pedal-changes");
        Assert.Equal(["right", "both"], pedal.OrderBy(r => r.Run.Id).Select(r => r.Run.Hands));
    }

    [Fact]
    public async Task History_distinguishes_unplayed_bars_from_clean_bars()
    {
        await using var host = new ComponentHost();
        PieceRun[] runs = [new(DateTimeOffset.Now, default, true, 60, "left", 1, true, 2, 3, 3, 1)];
        var view = host.Context.Render<DeepReview>(p => p.Add(c => c.Runs, runs)
            .Add(c => c.Review, SessionReview.Of(runs, 4)).Add(c => c.Bars, [1, 2, 3, 4]));
        Assert.Equal([false, false, true, true], view.FindAll(".review-cell").Select(b => b.HasAttribute("disabled")));
    }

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
