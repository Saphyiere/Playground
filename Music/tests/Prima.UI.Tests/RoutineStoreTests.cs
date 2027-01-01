using Prima.Core.Generation;
using Prima.Core.Routines;
using Prima.UI.Routines;
using Prima.UI.Storage;

namespace Prima.UI.Tests;

public class RoutineStoreTests
{
    [Fact]
    public async Task AcceptanceIsIdempotentAndNextDayStartsFreshWithoutChangingYourOwnRoutines()
    {
        await using var host = new ComponentHost();
        var mine = Own("Leaps", "octave-jump");
        await host.Store.SaveOwnRoutineAsync(mine);
        var job = ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        Assert.Null(await host.Store.GetActiveRoutineAsync());

        var accepted = await host.Store.AcceptRoutineAsync(job.Id);
        Assert.Equal(accepted.Revision, (await host.Store.AcceptRoutineAsync(job.Id)).Revision);
        var first = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 11, 13)))!;
        var execution = await host.Store.BeginRoutineExecutionAsync(first.Id, "jump");
        await host.Store.CompleteRoutineExecutionAsync(execution.Id);
        var again = (await host.Store.GetOrCreateRoutineDayAsync(first.Day))!;
        var next = (await host.Store.GetOrCreateRoutineDayAsync(first.Day.AddDays(1)))!;

        Assert.Equal(first.Id, again.Id);
        Assert.Equal(RoutineItemState.Done, again.Items[0].State);
        Assert.NotEqual(first.Id, next.Id);
        Assert.All(next.Items, i => Assert.Equal(RoutineItemState.NotStarted, i.State));
        Assert.Equal(mine.Items.Select(i => (i.Recipe.Id, i.Recipe.TargetId, i.Recipe.Minutes)), (await host.Store.GetRoutineDefinitionAsync(mine.Revision))!.Items.Select(i => (i.Recipe.Id, i.Recipe.TargetId, i.Recipe.Minutes)));
        Assert.Equal(accepted.Revision, (await host.Store.GetActiveRoutineAsync())!.Revision);
    }

    // A routine of yours changed (an activity added, one taken out, another moved): each day it was practiced keeps the progress of
    // those still in it, in the new order, and one added starts not started. Claude's can't be changed, nor taken away.
    [Fact]
    public async Task ARoutineOfYoursChangedKeepsEachDaysProgressAndClaudesIsKeptAsAccepted()
    {
        await using var host = new ComponentHost();
        var mine = Own("Leaps", "octave-jump", "jump-ladder", "chord-jump");
        await host.Store.SaveOwnRoutineAsync(mine);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 11, 20), mine.Revision))!;
        Assert.Equal(mine.Items.Select(i => i.Recipe.Id), day.Items.Select(i => i.ItemId));
        var done = await host.Store.BeginRoutineExecutionAsync(day.Id, mine.Items[1].Recipe.Id);
        await host.Store.CheckpointRoutineExecutionAsync(done.Id, 90);
        await host.Store.CompleteRoutineExecutionAsync(done.Id);

        var added = OwnRoutines.Activity(Exercises.Find("thirds")!);
        var changed = mine with { Items = [mine.Items[1], mine.Items[2], added] };
        await host.Store.SaveOwnRoutineAsync(changed);

        var after = (await host.Store.GetRoutineDayAsync(day.Id))!;
        Assert.Equal(changed.Items.Select(i => i.Recipe.Id), after.Items.Select(i => i.ItemId));
        Assert.Equal([RoutineItemState.Done, RoutineItemState.NotStarted, RoutineItemState.NotStarted], after.Items.Select(i => i.State));
        Assert.Equal(90, after.Items[0].ActiveSeconds);
        Assert.Equal("thirds", (await host.Store.GetRoutineDefinitionAsync(mine.Revision))!.Items[2].Recipe.TargetId);

        var job = ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        var claudes = await host.Store.AcceptRoutineAsync(job.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Store.SaveOwnRoutineAsync(claudes with { Provider = RoutineDefinition.Yours, Title = "Mine now" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Store.SaveOwnRoutineAsync(claudes with { Title = "Mine now" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Store.DeleteOwnRoutineAsync(claudes.Revision));
        Assert.Equal("Routine", (await host.Store.GetRoutineDefinitionAsync(claudes.Revision))!.Title);
    }

    // A routine of yours taken away goes with its days and Today's following it; the runs played in it stay, as runs of their
    // exercises.
    [Fact]
    public async Task ARoutineOfYoursTakenAwayLeavesItsRunsAndTodayGoesBackToTheStandardPlan()
    {
        await using var host = new ComponentHost();
        var mine = Own("Leaps", "octave-jump");
        await host.Store.SaveOwnRoutineAsync(mine);
        await host.Store.FollowRoutineAsync(mine.Revision);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(today))!;
        var execution = await host.Store.BeginRoutineExecutionAsync(day.Id, mine.Items[0].Recipe.Id);
        await host.Store.RecordRoutineAttemptAsync(execution.Id, "run", new AttemptRecord(0, DateTimeOffset.Now, today, "exercise", "in time", "octave-jump", null, 72, null, "{}", "[]", null, "{}", 1, true, null), 60);
        Assert.Single(await host.Store.GetRoutineRunsAsync());

        await host.Store.DeleteOwnRoutineAsync(mine.Revision);

        Assert.Null(await host.Store.GetRoutineDefinitionAsync(mine.Revision));
        Assert.Null(await host.Store.GetActiveRoutineAsync());
        Assert.Empty(await host.Store.GetRoutineTimesAsync());
        Assert.Empty(await host.Store.GetRoutineRunsAsync());
        Assert.Equal(72, Assert.Single(await host.Store.GetAttemptsAsync(today, "exercise")).Tempo);
    }

    // Again, on a day a routine is finished: every activity is open once more and its minutes count from where its clock stood,
    // so it isn't done until they're played once more; the day keeps the time of both times through.
    [Fact]
    public async Task AFinishedRoutineStartedAgainOpensEveryActivityWithItsMinutesToCountAfresh()
    {
        await using var host = new ComponentHost();
        var mine = Own("Leaps", "octave-jump", "jump-ladder");
        await host.Store.SaveOwnRoutineAsync(mine);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 12, 31), mine.Revision))!;
        var minutes = mine.Items[0].Recipe.Minutes * 60;
        foreach (var item in mine.Items)
        {
            var run = await host.Store.BeginRoutineExecutionAsync(day.Id, item.Recipe.Id);
            await host.Store.CheckpointRoutineExecutionAsync(run.Id, item.Recipe.Minutes * 60 + 5);
            await host.Store.CompleteRoutineExecutionAsync(run.Id);
        }
        var finished = (await host.Store.GetRoutineDayAsync(day.Id))!;
        Assert.All(finished.Items, i => Assert.Equal(RoutineItemState.Done, i.State));

        await host.Store.RestartRoutineDayAsync(day.Id);

        var again = (await host.Store.GetRoutineDayAsync(day.Id))!;
        Assert.All(again.Items, i => Assert.Equal(RoutineItemState.NotStarted, i.State));
        Assert.Equal(finished.Items.Select(i => i.ActiveSeconds), again.Items.Select(i => i.ActiveSeconds));
        Assert.Equal(finished.Items.Select(i => i.ActiveSeconds), again.Items.Select(i => i.Earlier));

        // The first activity taken up again is the day's same one, open, with the time already on it.
        var taken = await host.Store.BeginRoutineExecutionAsync(day.Id, mine.Items[0].Recipe.Id);
        Assert.Equal(finished.Items[0].LastExecutionId, taken.Id);
        Assert.Equal(RoutineItemState.InProgress, taken.State);
        Assert.Equal(minutes + 5, taken.Earlier);
        var attempt = new AttemptRecord(0, DateTimeOffset.UtcNow, day.Day, "exercise", "in time", "octave-jump", null, 60, null, "{}", "[]", null, "{\"inTime\":0.95}", 0.95, true, null);

        // A run ten seconds in doesn't finish it, though the day's time on it is past its minutes.
        await host.Store.RecordRoutineAttemptAsync(taken.Id, "second-time-1", attempt, taken.ActiveSeconds + 10, 1);
        Assert.Equal(RoutineItemState.InProgress, (await host.Store.GetRoutineExecutionAsync(taken.Id))!.State);

        // Its minutes played once more do.
        await host.Store.RecordRoutineAttemptAsync(taken.Id, "second-time-2", attempt, taken.ActiveSeconds + minutes, 1);
        var done = (await host.Store.GetRoutineExecutionAsync(taken.Id))!;
        Assert.Equal(RoutineItemState.Done, done.State);
        Assert.Equal(2 * minutes + 5, done.ActiveSeconds);

        // How the routine is going counts both times through.
        var times = (await host.Store.GetRoutineTimesAsync()).Where(t => t.Revision == mine.Revision).ToList();
        Assert.Equal(2 * minutes + 5 + mine.Items[1].Recipe.Minutes * 60 + 5, times.Sum(t => t.Seconds));
    }

    // A routine of your own, of these exercises.
    internal static RoutineDefinition Own(string title, params string[] exercises) =>
        new(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, title, "", new(5, ""), new(DateTimeOffset.UtcNow, []), null,
            RoutineDefinition.Yours, "", [.. exercises.Select(id => OwnRoutines.Activity(Exercises.Find(id)!))]);

    [Fact]
    public async Task AttemptsAndTimeAreCreditedOnceWhileKeepingTheirMaterialAndStartingDay()
    {
        await using var host = new ComponentHost();
        var job = ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        await host.Store.AcceptRoutineAsync(job.Id);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 11, 13)))!;
        var execution = await host.Store.BeginRoutineExecutionAsync(day.Id, "jump");
        await host.Store.CheckpointRoutineExecutionAsync(execution.Id, 30);
        var attempt = new AttemptRecord(0, DateTimeOffset.UtcNow, day.Day.AddDays(1), "exercise", "in time", "octave-jump", null, 60, null, "{}", "[]", null, "{\"inTime\":0.95}", 0.95, true, null);
        var ids = await Task.WhenAll(host.Store.RecordRoutineAttemptAsync(execution.Id, "same-run", attempt, 60, 1), host.Store.RecordRoutineAttemptAsync(execution.Id, "same-run", attempt, 60, 1));
        await host.Store.CheckpointRoutineExecutionAsync(execution.Id, 55);

        Assert.Equal(ids[0], ids[1]);
        var kept = Assert.Single(await host.Store.GetAttemptsAsync(day.Day));
        Assert.Equal("exercise", kept.Kind);
        Assert.Equal("octave-jump", kept.SetId);
        Assert.Equal(day.Day, kept.Day);
        var saved = (await host.Store.GetRoutineExecutionAsync(execution.Id))!;
        Assert.Equal(60, saved.ActiveSeconds);
        Assert.Equal(1, saved.CompletedPasses);
        Assert.Equal(1, Assert.Single(await host.Store.GetDaysAsync(day.Day)).Minutes);
    }

    [Fact]
    public async Task RecoveryPausesPracticeAndNeverRequeuesAnUncertainPaidRequest()
    {
        await using var host = new ComponentHost();
        var job = ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        await host.Store.AcceptRoutineAsync(job.Id);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 11, 13)))!;
        var execution = await host.Store.BeginRoutineExecutionAsync(day.Id, "jump");
        await host.Store.CheckpointRoutineExecutionAsync(execution.Id, 19);
        var pending = job with { Id = "pending", State = RoutineGenerationState.Running, Dispatched = true, Draft = null, Prepared = null };
        await host.Store.CreateRoutineJobAsync(pending);
        await host.Store.RecoverRoutineJobsAsync();

        Assert.Equal(RoutineGenerationState.Interrupted, (await host.Store.GetRoutineJobAsync(pending.Id))!.State);
        Assert.True((await host.Store.GetRoutineJobAsync(pending.Id))!.Dispatched);
        var paused = (await host.Store.GetRoutineExecutionAsync(execution.Id))!;
        Assert.Equal(RoutineItemState.Paused, paused.State);
        Assert.Equal(19, paused.ActiveSeconds);
        Assert.Equal(execution.Id, (await host.Store.BeginRoutineExecutionAsync(day.Id, "jump")).Id);
    }

    [Fact]
    public async Task FeedbackIsMetadataAndReplacementDoesNotRewriteAcceptedHistory()
    {
        await using var host = new ComponentHost();
        var firstJob = ReadyJob();
        await host.Store.CreateRoutineJobAsync(firstJob);
        var original = await host.Store.AcceptRoutineAsync(firstJob.Id);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 11, 13)))!;
        var execution = await host.Store.BeginRoutineExecutionAsync(day.Id, "jump");
        await host.Store.SaveRoutineFeedbackAsync(execution.Id, "hard");
        var changedItem = firstJob.Prepared![0].Recipe with { Tempo = 40 };
        var secondJob = ReadyJob() with { Id = "replacement", Draft = firstJob.Draft! with { Items = [changedItem] }, Prepared = [new(changedItem, "", null)] };
        await host.Store.CreateRoutineJobAsync(secondJob);
        var replacement = await host.Store.AcceptRoutineAsync(secondJob.Id);

        Assert.Empty(await host.Store.GetAttemptsAsync(day.Day));
        Assert.Equal("hard", (await host.Store.GetRoutineExecutionAsync(execution.Id))!.Feedback);
        Assert.Equal(60, (await host.Store.GetRoutineDefinitionAsync(original.Revision))!.Items[0].Recipe.Tempo);
        Assert.Equal(40, replacement.Items[0].Recipe.Tempo);
        Assert.Equal(replacement.Revision, (await host.Store.GetActiveRoutineAsync())!.Revision);
        await host.Store.DeactivateRoutineAsync();
        Assert.Null(await host.Store.GetActiveRoutineAsync());
        Assert.NotNull(await host.Store.GetRoutineDefinitionAsync(original.Revision));
    }

    [Fact]
    public async Task DurationCompletesAnItemOnlyAtACompletedRunBoundary()
    {
        await using var host = new ComponentHost();
        var job = ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        await host.Store.AcceptRoutineAsync(job.Id);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(new(2026, 11, 13)))!;
        var execution = await host.Store.BeginRoutineExecutionAsync(day.Id, "jump");
        await host.Store.CheckpointRoutineExecutionAsync(execution.Id, 125);
        Assert.Equal(RoutineItemState.InProgress, (await host.Store.GetRoutineExecutionAsync(execution.Id))!.State);
        var attempt = new AttemptRecord(0, DateTimeOffset.UtcNow, day.Day, "exercise", "wait", "octave-jump", null, null, null, null, "[]", null, "{}", null, false, null);
        await host.Store.RecordRoutineAttemptAsync(execution.Id, "interrupted", attempt, 126);
        Assert.Equal(RoutineItemState.InProgress, (await host.Store.GetRoutineExecutionAsync(execution.Id))!.State);
        await host.Store.RecordRoutineAttemptAsync(execution.Id, "complete", attempt, 130, 1);
        Assert.Equal(RoutineItemState.Done, (await host.Store.GetRoutineExecutionAsync(execution.Id))!.State);
        Assert.Equal(RoutineItemState.Done, (await host.Store.GetRoutineDayAsync(day.Id))!.Items[0].State);
    }

    [Fact]
    public async Task ReceivedDraftIsPreparedLocallyOnRecovery()
    {
        await using var host = new ComponentHost();
        var job = ReadyJob() with { State = RoutineGenerationState.Running, Dispatched = true, Prepared = null };
        await host.Store.CreateRoutineJobAsync(job);
        await host.Store.RecoverRoutineJobsAsync();
        var recovered = (await host.Store.GetRoutineJobAsync(job.Id))!;
        Assert.Equal(RoutineGenerationState.Ready, recovered.State);
        Assert.NotEmpty(recovered.Prepared!);
        Assert.Equal(job.Id, recovered.Id);
        Assert.Null(await host.Store.GetActiveRoutineAsync());
    }

    // Every routine accepted is kept to follow again; each keeps its own progress for the day, whichever is followed between.
    [Fact]
    public async Task EveryAcceptedRoutineIsKeptToFollowAgainWithItsOwnProgressForTheDay()
    {
        await using var host = new ComponentHost();
        var (first, second) = (ReadyJob(), ReadyJob() with { Draft = new("Second routine", "Practice", ReadyJob().Draft!.Items) });
        await host.Store.CreateRoutineJobAsync(first);
        await host.Store.CreateRoutineJobAsync(second);
        var older = await host.Store.AcceptRoutineAsync(first.Id);
        var today = new DateOnly(2026, 11, 15);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(today))!;
        // Practised: a minute played, then done ("last practiced" needs time played).
        var practised = await host.Store.BeginRoutineExecutionAsync(day.Id, "jump");
        await host.Store.CheckpointRoutineExecutionAsync(practised.Id, 60);
        await host.Store.CompleteRoutineExecutionAsync(practised.Id);
        var newer = await host.Store.AcceptRoutineAsync(second.Id);

        Assert.Equal([newer.Revision, older.Revision], (await host.Store.GetRoutineDefinitionsAsync()).Select(r => r.Revision));
        Assert.Equal(newer.Revision, (await host.Store.GetActiveRoutineAsync())!.Revision);
        Assert.Equal(today, (await host.Store.GetRoutineLastPracticedAsync())[older.Revision]);
        Assert.False((await host.Store.GetRoutineLastPracticedAsync()).ContainsKey(newer.Revision));
        Assert.All((await host.Store.GetOrCreateRoutineDayAsync(today))!.Items, i => Assert.Equal(RoutineItemState.NotStarted, i.State));

        await host.Store.FollowRoutineAsync(older.Revision);
        Assert.Equal(older.Revision, (await host.Store.GetActiveRoutineAsync())!.Revision);
        Assert.Equal(RoutineItemState.Done, Assert.Single((await host.Store.GetOrCreateRoutineDayAsync(today))!.Items).State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Store.FollowRoutineAsync("gone"));
        Assert.Equal(older.Revision, (await host.Store.GetActiveRoutineAsync())!.Revision);
    }

    // The owner's rule 38, decided 15 November (the review of main at a7ab94d, part 5): "last practiced" needs time played; an
    // activity only opened or skipped doesn't count.
    [Fact]
    public async Task LastPracticedNeedsTimePlayedAnActivityOnlyOpenedOrSkippedDoesntCount()
    {
        await using var host = new ComponentHost();
        var job = ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        var routine = await host.Store.AcceptRoutineAsync(job.Id);
        var (monday, tuesday, wednesday) = (new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 11));

        // Monday, the activity opened and left; Tuesday, skipped.
        await host.Store.BeginRoutineExecutionAsync((await host.Store.GetOrCreateRoutineDayAsync(monday))!.Id, "jump");
        var skipped = await host.Store.BeginRoutineExecutionAsync((await host.Store.GetOrCreateRoutineDayAsync(tuesday))!.Id, "jump");
        await host.Store.CompleteRoutineExecutionAsync(skipped.Id, skipped: true);

        Assert.False((await host.Store.GetRoutineLastPracticedAsync()).ContainsKey(routine.Revision));

        // Wednesday, played for half a minute and then skipped: that was practice.
        var played = await host.Store.BeginRoutineExecutionAsync((await host.Store.GetOrCreateRoutineDayAsync(wednesday))!.Id, "jump");
        await host.Store.CheckpointRoutineExecutionAsync(played.Id, 30);
        await host.Store.CompleteRoutineExecutionAsync(played.Id, skipped: true);

        Assert.Equal(wednesday, (await host.Store.GetRoutineLastPracticedAsync())[routine.Revision]);
    }

    internal static RoutineGenerationJob ReadyJob()
    {
        var item = new RoutineItem { Id = "jump", Kind = "exercise", TargetId = "octave-jump", Title = "Jump", Purpose = "Land accurately", Hands = HandUse.Right, Mode = "time", Tempo = 60 };
        return new(Guid.NewGuid().ToString("N"), 0, RoutineGenerationState.Ready, DateTimeOffset.UtcNow, new(10, "Practice jumps"),
            new(DateTimeOffset.UtcNow, []), null, "test", "explicit-model", new("Routine", "Practice", [item]), [new(item, "", null)]);
    }
}
