using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Practice;
using Prima.Core.Timing;
using Prima.UI.Components;
using Prima.UI.Host;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class RhythmDrillTests
{
    [Fact]
    public async Task ThreeTriesUseTheSameMusicWithLessClickAndKeepPulseSeparateFromTheRhythm()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var view = host.Context.Render<RhythmPractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var practice = view.FindComponent<Piece>().Instance;
        var player = view.FindComponent<PlayAlong>().Instance;
        var sheet = view.FindComponent<Sheet>().Instance;
        Assert.True(player.RhythmOnly);
        Assert.Empty(view.FindAll(".bar-strip"));
        await view.InvokeAsync(() => practice.Chose(2));
        Assert.True(practice.FromFirstBar);

        foreach (var stage in new[] { ClickStage.Throughout, ClickStage.CountInOnly, ClickStage.Silent })
        {
            await view.InvokeAsync(() => practice.StartRunAsync());
            var run = registry.Current!;
            Assert.Equal(stage, run.Plan!.Stage);
            Assert.Equal(1, run.Plan.CountInBars);
            var beats = run.Plan.BeatsPerBar;
            Assert.Equal(Enumerable.Range(0, beats).Select(i => (double)i), run.Expected.Take(beats).Select(n => n.Beat));
            Assert.Equal(player.Music!.Notes.Skip(beats).Select(n => n.Tick / (double)player.Music.BeatTicks), run.Expected.Skip(beats).Select(n => n.Beat));
            Assert.True(run.Expected.Count > beats);
            foreach (var (midi, beat, _) in run.Expected)
            {
                // Tap an unrelated key. The preparation bar is uniformly late, the written rhythm on time.
                clock.NowNs = run.TimeAt(beat) + (beat < beats ? run.Plan.BeatNs / 10 : 0);
                piano.Play(midi - 7, clock.NowNs);
                clock.NowNs += 20_000_000;
                piano.Release(midi - 7, clock.NowNs);
            }
            clock.NowNs = run.TimeAt(100);
            view.WaitForElement("[data-action=new-rhythm]:enabled");
            var result = view.FindComponent<PlaySummary>().Instance.Outcome!;
            Assert.NotNull(result.Rhythm);
            Assert.Equal(10, result.Rhythm.PulseLeanPercent, 2);
            Assert.Equal(0, result.Rhythm.LeanPercent, 2);
            Assert.Equal(1, result.Rhythm.Accuracy);
            Assert.Equal(run.Expected.Count, result.InTime!.Right);
            Assert.Same(sheet, view.FindComponent<Sheet>().Instance);
        }

        var attempts = await host.Store.GetAttemptsAsync(DateOnly.MinValue, "rhythm");
        Assert.Equal(3, attempts.Count);
        Assert.Single(attempts.Select(a => a.Seed).Distinct());
        var history = await host.Store.GetPieceRunsAsync("drill-rhythm");
        Assert.Equal(attempts.Select(a => a.Id), history.Select(h => h.Run.Id));
        Assert.Equal(sheet.Mei, await host.Store.GetRunScoreAsync(Assert.Single(history.Select(h => h.Run.ScoreRevision).Distinct())!));
        Assert.Equal(RhythmState.Start.After(1), await host.Store.GetTrackAsync<RhythmState>("rhythm"));
        Assert.False(player.CanStart);

        await view.Find("[data-action=new-rhythm]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.NotSame(sheet, view.FindComponent<Sheet>().Instance));
        Assert.Empty(view.FindComponents<PlaySummary>());
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance.CanStart));
        Assert.Equal(ClickStage.CountInOnly, view.FindComponent<PlayAlong>().Instance.RhythmStage);
    }

    [Fact]
    public async Task LoopStartsAnotherSetWithItsNewClickStageAndClearsTheLastSummary()
    {
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true), clock: clock);
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var view = host.Context.Render<RhythmPractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var practice = view.FindComponent<Piece>().Instance;
        for (var i = 0; i < 3; i++)
        {
            if (i == 2) await view.Find(".drill-loop [role=switch]").ClickAsync(new MouseEventArgs());
            await view.InvokeAsync(() => practice.StartRunAsync());
            clock.NowNs = registry.Current!.TimeAt(100);
            view.WaitForElement("[data-action=new-rhythm]:enabled");
        }
        var next = await host.Store.GetTrackAsync<RhythmState>("rhythm");
        Assert.NotNull(next);
        view.WaitForAssertion(() => Assert.Equal(Phase.CountIn, registry.Current?.Phase), TimeSpan.FromSeconds(8));
        Assert.Equal(next.Stage, registry.Current!.Plan!.Stage);
        Assert.Empty(view.FindComponents<PlaySummary>());
        await view.InvokeAsync(practice.StopAndSaveAsync);
        Assert.Equal(3, (await host.Store.GetAttemptsAsync(DateOnly.MinValue, "rhythm")).Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StoppingDuringTheCountInOrPulseDoesNotConsumeATry(bool inRoutine)
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        RoutineDay? day = null;
        if (inRoutine)
        {
            var item = OwnRoutines.Activity(Exercises.Find("rhythm")!);
            var routine = await service.MakeAsync("Pulse", [item]);
            day = await service.DayAsync(routine.Revision);
            var route = await service.OpenAsync(day!.Id, item.Recipe.Id);
            host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(route);
        }
        var view = host.Context.Render<RhythmPractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var practice = view.FindComponent<Piece>().Instance;
        await view.InvokeAsync(() => practice.StartRunAsync());
        await view.InvokeAsync(practice.StopAndSaveAsync);
        Assert.Empty(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "rhythm"));
        for (var i = 0; i < 3; i++)
        {
            await view.InvokeAsync(() => practice.StartRunAsync());
            var run = registry.Current!;
            Assert.Equal(ClickStage.Throughout, run.Plan!.Stage);
            clock.NowNs = run.TimeAt(0);
            piano.Play(53, clock.NowNs);
            clock.NowNs += 30_000_000;
            piano.Release(53, clock.NowNs);
            await view.InvokeAsync(practice.StopAndSaveAsync);
        }
        var attempts = await host.Store.GetAttemptsAsync(DateOnly.MinValue, "rhythm");
        Assert.Equal(3, attempts.Count);
        Assert.All(attempts, attempt =>
        {
            Assert.Null(attempt.Headline);
            Assert.False(attempt.Clean);
            Assert.Single(JsonSerializer.Deserialize<double[][]>(attempt.Played)!);
        });
        var history = await host.Store.GetPieceRunsAsync("drill-rhythm");
        Assert.Equal(3, history.Count);
        Assert.All(history, saved =>
        {
            Assert.True(saved.Run.Stopped);
            Assert.Equal(1, saved.Run.Notes);
        });
        Assert.Null(await host.Store.GetTrackAsync<RhythmState>("rhythm"));
        if (day is not null)
        {
            Assert.Equal(0, Assert.Single((await service.GetDayAsync(day.Id))!.Items).CompletedPasses);
            Assert.Equal(attempts.Select(a => a.Id).Order(), (await host.Store.GetRoutineAttemptIdsAsync(day.Revision, day.Items[0].ItemId)).Order());
        }
        var today = DateOnly.FromDateTime(DateTime.Now);
        Assert.DoesNotContain(await host.Store.GetDaysAsync(today), d => d.StepsDone.Contains(StepKind.Rhythm.ToString()));
    }
}
