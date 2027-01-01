using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Keyboard;
using Prima.Core.Music;
using Prima.Core.Practice;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Library;
using Prima.UI.Layout;
using Prima.UI.Looks;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;
using Key = Prima.Core.Music.Key;

namespace Prima.UI.Tests;

public class PracticeContinuityTests
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    [Fact]
    public async Task RoutineExercisesLeaveTheStandaloneBarSelectionAlone()
    {
        const string id = "exercise-hanon-06";
        await using var host = new ComponentHost(new ExercisePiecesUiTests.ExerciseBundle(id));
        await host.Context.Services.GetRequiredService<LibraryPrep>().EnsureExercisesAsync();
        const string selection = """{"from":4,"to":5}""";
        await host.Store.SetPieceAsync(id, position: selection);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var exercise = Core.Generation.Exercises.Find("hanon-06")!;
        var routine = await service.MakeAsync("Hanon", [OwnRoutines.Activity(exercise)]);
        var day = await service.DayAsync(routine.Revision);
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(await service.OpenAsync(day!.Id, routine.Items[0].Recipe.Id));
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, exercise.Id));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var player = view.FindComponent<PlayAlong>().Instance;
        Assert.Null(player.Music!.LoopBars);
        Assert.Equal(1, player.Music.Notes[0].Bar);
        await view.InvokeAsync(() => view.FindComponent<Piece>().Instance.Looped(2, 3));
        Assert.Equal(2, player.Music.LoopBars);
        await host.Context.DisposeComponentsAsync();
        Assert.Equal(selection, (await host.Store.GetPieceAsync(id))!.Position);
    }

    [Fact]
    public async Task ADeletedGuidedCopyKeepsItsExactScoreAndBothStoppedAndCompleteRuns()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var lesson = Lessons.All.Single(l => l.StandardKey == "hanon-focus");
        var study = lesson.Items.First(s => s.Recipe.TargetId == "hanon-06" && s.Recipe.Mode == "wait");
        var copy = await service.MakeAsync("Returns", [study]);
        var day = await service.DayAsync(copy.Revision);
        var execution = await service.BeginExecutionAsync(day!.Id, study.Recipe.Id);
        var view = host.Context.Render<RoutinePlay>(p => p.Add(c => c.ExecutionId, execution.Id));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var player = view.FindComponent<PlayAlong>().Instance;
        var music = player.Music!;
        foreach (var stop in new[] { true, false })
        {
            var reached = stop ? 2 : music.Notes.Count;
            var wait = new WaitResult(reached, music.Notes.Count, reached, 0, 6);
            var result = new PlayOutcome(PlayMode.WaitForMe, null, wait, [], stop, 1)
            {
                Marks = [.. music.Notes.Take(reached).Select(n => new SheetMark(n.Id, "right"))],
            };
            await view.InvokeAsync(() => player.OnPracticeStarting.InvokeAsync());
            await view.InvokeAsync(() => player.OnFinished.InvokeAsync(result));
        }
        Assert.Single(await service.RunsAsync(), r => r.Revision == copy.Revision);
        await host.Context.DisposeComponentsAsync();
        await service.DeleteAsync(copy.Revision);
        Assert.Empty(await host.Store.GetPieceRunsAsync());
        var runs = await host.Store.GetPieceRunsAsync(includeActivities: true);
        Assert.Equal([(true, 2), (false, music.Notes.Count)], runs.Select(r => (r.Run.Stopped, r.Run.Notes)));
        Assert.Single(await host.Store.GetTracksAsync("run-score:"));
        Assert.Equal(runs[0].Run.ScoreRevision, runs[1].Run.ScoreRevision);
        Assert.Equal(execution.Item.Mei, await host.Store.GetRunScoreAsync(runs[0].Run.ScoreRevision!));
        var historyList = host.Context.Render<PracticeHistory>();
        historyList.WaitForAssertion(() => Assert.Equal(2, historyList.FindAll("[data-run]").Count));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"history?run={runs[0].Run.Id}");
        var history = host.Context.Render<PracticeHistory>();
        history.WaitForElement("[data-action=review-details]").Click();
        history.WaitForAssertion(() => Assert.Equal(execution.Item.Mei, history.FindComponent<Sheet>().Instance.Mei));
        var selected = Assert.Single(history.FindComponent<DeepReview>().Instance.Runs);
        Assert.True(selected.Stopped);
        Assert.Equal(2, selected.Right);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FiveMinutesNeedsNotesAndTwoTimedPassagesInEitherOrder(bool notesFirst)
    {
        await using var host = new ComponentHost();
        var plan = DailyPlan.Build(Today, 20, 1, false, shortPlan: true);
        await host.Store.SavePlanAsync(Today, JsonSerializer.Serialize(plan, Storage.PrimaStore.Json));
        if (notesFirst) await host.Store.MarkStepAsync(Today, StepKind.Notes);
        host.Context.Services.GetRequiredService<PrimaSettings>().LookSeconds = 0;
        var view = host.Context.Render<SightRead>();
        await view.WaitForElement(".control-row-play .mu-primary").ClickAsync(new MouseEventArgs());
        string? last = null;
        for (var i = 1; i <= 2; i++)
        {
            // The passage is on practice mode's stand, a new one each time.
            view.WaitForAssertion(() =>
            {
                Assert.True(view.FindComponent<Piece>().Instance.Ready);
                Assert.NotEqual(last, view.FindComponent<Sheet>().Instance.Mei);
            });
            var player = view.FindComponent<PlayAlong>().Instance;
            last = view.FindComponent<Sheet>().Instance.Mei;
            var score = MeiReader.Read(last);
            // One key played: a run to its end with none at all is no reading.
            PlayedNote[] played = [new(60, 0, 100_000_000, 80)];
            var result = PassageScorer.Score(score.Expected(), beat => (long)(beat * 1e9), score.Meter.BeatTicks, 1e9, 4e9, played, 0);
            var how = new PlayOutcome(PlayMode.InTime, result, null, played, false, 1) { TimeAt = beat => (long)(beat * 1e9) };
            await view.InvokeAsync(() => player.OnFinished.InvokeAsync(how));
            if (i == 1)
            {
                Assert.False(Assert.Single(await host.Store.GetDaysAsync(Today)).ShortDone);
                await view.WaitForElement(".play-foot [data-piano=go]").ClickAsync(new MouseEventArgs());
            }
        }
        if (!notesFirst) await host.Store.MarkStepAsync(Today, StepKind.Notes);
        var day = Assert.Single(await host.Store.GetDaysAsync(Today));
        Assert.True(day.ShortDone);
        Assert.DoesNotContain(StepKind.SightReading + ";", day.StepsDone);
    }

    [Fact]
    public async Task FailedLookApplicationIsRetriedAndLaterChangesStillReachThePage()
    {
        await using var host = new ComponentHost();
        host.Browser.FailNextLook = true;
        var view = host.Context.Render<MainLayout>();
        view.WaitForElement(".shell");
        view.Render();
        view.WaitForAssertion(() => Assert.Contains((Look.Porcelain.Id, Accent.Red.Id), host.Browser.AppliedLooks), TimeSpan.FromSeconds(2));
        var setting = host.Context.Services.GetRequiredService<LookSetting>();
        await view.InvokeAsync(() => setting.Choose(Look.Night));
        await view.InvokeAsync(() => setting.ChooseAccent(Accent.Blue));
        view.WaitForAssertion(() => Assert.Equal((Look.Night.Id, Accent.Blue.Id), host.Browser.AppliedLooks.Last()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void AnIntervalFigureStaysPlayableAtEitherEndOfThePiano(int direction)
    {
        var start = Spelled.FromDiatonic(direction == 1 ? 32 : 21);
        var drill = Core.Generation.Drills.Figure(direction == 1 ? 1 : 2, start, [.. Enumerable.Repeat(7 * direction, 4)], new Key(0));
        var notes = drill.Answer.Select(chord => Assert.Single(chord)).ToList();
        Assert.Equal(start.Midi, notes[0]);
        Assert.Equal(notes, drill.Score.Expected().Select(n => n.Midi));
        Assert.All(notes, midi => Assert.True(NoteName.OnPiano(midi)));
        Assert.All(notes.Zip(notes.Skip(1)), pair => Assert.Equal(12, Math.Abs(pair.Second - pair.First)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExerciseOptionsAreEnabledAgainAfterListening(bool stop)
    {
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true, takesNotes: true), clock: clock);
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        view.WaitForElement(".choice-change");
        var player = view.FindComponent<PlayAlong>().Instance;
        await view.InvokeAsync(() => player.Listen());
        Assert.True(player.Listening);
        Assert.True(view.FindComponent<ChoiceCard>().Instance.Disabled);
        if (stop) await view.InvokeAsync(player.StopAndSaveAsync);
        else clock.NowNs = host.Context.Services.GetRequiredService<SessionRegistry>().Current!.TimeAt(250);
        view.WaitForAssertion(() =>
        {
            Assert.False(player.Listening);
            Assert.False(view.FindComponent<ChoiceCard>().Instance.Disabled);
        });
    }

    [Fact]
    public async Task ExerciseHistoryReopensThePlayedKeyAndVariationIncludingBarsBeyondTheUsualVersion()
    {
        const string id = "scale-parting";
        const string pieceId = "exercise-" + id;
        await using var host = new ComponentHost(new ExercisePiecesUiTests.ExerciseBundle(pieceId));
        await host.Context.Services.GetRequiredService<LibraryPrep>().EnsureExercisesAsync();
        var choice = new ExerciseChoice(1, false, HandUse.Together, 60) { Variation = "size=2;touch=detached" };
        await host.Store.SaveTrackAsync("exercise:" + id, choice);
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var player = view.FindComponent<PlayAlong>().Instance;
        var written = player.Music!.Score;
        var last = written.Bars[^1].Number;
        Assert.True(last > MeiReader.Read((await host.Store.GetMeiAsync(pieceId))!).Bars[^1].Number);
        var notes = written.Expected();
        var wait = new WaitResult(notes.Count, notes.Count, notes.Count, 0, 20);
        var run = new PlayOutcome(PlayMode.WaitForMe, null, wait, [], false, last) { Marks = [new SheetMark(notes[^1].Id, "right")] };
        await view.InvokeAsync(() => player.OnStarting.InvokeAsync());
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(run));
        await view.InvokeAsync(() => view.FindComponent<PracticeStrip>().Instance.OnFinish.InvokeAsync());
        var saved = Assert.Single(await host.Store.GetPieceRunsAsync(pieceId));
        await host.Store.SaveTrackAsync("exercise:" + id, choice with { Fifths = 0, Variation = null });
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"library/{pieceId}/history?run={saved.Run.Id}");
        var history = host.Context.Render<PracticeHistory>(p => p.Add(c => c.Id, pieceId));
        history.WaitForElement("[data-action=review-details]").Click();
        history.WaitForAssertion(() => Assert.Single(history.FindComponents<DeepReview>()));
        var details = history.FindComponent<DeepReview>().Instance;
        Assert.Contains(last, details.Bars);
        await history.InvokeAsync(() => details.OnPick.InvokeAsync(last));
        var shown = MeiReader.Read(history.FindComponent<Sheet>().Instance.Mei);
        Assert.Equal(written.Key, shown.Key);
        Assert.Equal(notes.Select(n => (n.Midi, n.Bar)), shown.Expected().Select(n => (n.Midi, n.Bar)));
    }

    [Fact]
    public async Task TwoStoppedScalesKeepTheirPartialResultsAndLeaveTheTempoAlone()
    {
        var piano = new TestPiano(plugged: true);
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var choice = new TechniqueChoice(new Key(0), ScaleKind.Major, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync("technique-choice:scales", choice);
        var state = $"technique:scales:{choice.Item("scales").Id}:Right";
        await host.Store.SaveTrackAsync(state, TechniqueState.New with { Tempo = 72 });
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.Equal(72, view.FindComponent<PlayAlong>().Instance.Tempo));
        var player = view.FindComponent<PlayAlong>().Instance;
        for (var repeat = 0; repeat < 2; repeat++)
        {
            await view.InvokeAsync(() => player.Start());
            var session = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
            clock.NowNs = session.TimeAt(0);
            var midi = player.Music!.Notes[0].Midi + repeat;
            await view.InvokeAsync(() => piano.Play(midi, clock.NowNs));
            clock.NowNs += 80_000_000;
            await view.InvokeAsync(() => piano.Release(midi, clock.NowNs));
            await view.InvokeAsync(player.StopAndSaveAsync);
        }
        var attempts = await host.Store.GetAttemptsAsync(Today, "scale");
        Assert.Equal(2, attempts.Count);
        Assert.Equal(72, (await host.Store.GetTrackAsync<TechniqueState>(state))!.Tempo);
        Assert.All(attempts, attempt =>
        {
            using var result = JsonDocument.Parse(attempt.Measures);
            Assert.True(result.RootElement.GetProperty("stopped").GetBoolean());
            Assert.Equal(1, result.RootElement.GetProperty("notes").GetInt32());
            Assert.False(result.RootElement.TryGetProperty("valid", out _));
            Assert.Null(attempt.Headline);
            Assert.Single(JsonSerializer.Deserialize<double[][]>(attempt.Played)!);
        });
        var saved = await host.Store.GetPieceRunsAsync("drill-scales");
        Assert.Equal(attempts.Select(a => a.Id), saved.Select(r => r.Run.Id));
        Assert.True(saved[1].Run.Stopped);
        Assert.Equal(0, saved[1].Run.Right);
        var marks = await host.Store.GetRunMarksAsync([attempts[1].Id]);
        using var kept = JsonDocument.Parse(marks[attempts[1].Id]);
        var wrong = Assert.Single(kept.RootElement.GetProperty("other").EnumerateArray());
        Assert.Equal(player.Music!.Notes[0].Id, wrong[0].GetString());
        Assert.Equal("wrong", wrong[1].GetString());
    }

    [Theory]
    [InlineData("scales")]
    [InlineData("arpeggios")]
    [InlineData("independence")]
    public async Task TechniqueSupportsThePiecePlayersOtherHandAndPerHandTempo(string drill)
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true, takesNotes: true));
        var choice = new TechniqueChoice(new Key(1), ScaleKind.Major, 1, HandUse.Left, 2);
        await host.Store.SaveTrackAsync($"technique-choice:{drill}", choice);
        var tempoKey = $"technique:{drill}:{choice.Item(drill).Id}";
        await host.Store.SaveTrackAsync($"{tempoKey}:Left", TechniqueState.New with { Tempo = 64 });
        await host.Store.SaveTrackAsync($"{tempoKey}:Right", TechniqueState.New with { Tempo = 80 });
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"drills/{drill}");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.Equal(64, view.FindComponent<PlayAlong>().Instance.Tempo));
        var player = view.FindComponent<PlayAlong>().Instance;
        var left = choice.Item(drill).Left.Select(n => n.Midi);
        var right = (choice with { Hands = HandUse.Right }).Item(drill).Right.Select(n => n.Midi);
        Assert.Equal(left, player.Music!.Notes.Select(n => n.Midi));
        Assert.Null(player.Music.PianoPart);
        view.Find("[data-action=more]").Click();
        view.WaitForElement("[data-action=play-along-other]:enabled").Click();
        view.WaitForAssertion(() => Assert.Equal(right, player.Music!.PianoPart!.Select(n => n.Midi)));
        await view.InvokeAsync(() => player.HandChanged.InvokeAsync(HandUse.Right));
        view.WaitForAssertion(() => Assert.Equal(80, player.Tempo));
        Assert.Equal(right, player.Music!.Notes.Select(n => n.Midi));
        Assert.Equal(left, player.Music.PianoPart!.Select(n => n.Midi));
        await view.InvokeAsync(() => player.HandChanged.InvokeAsync(HandUse.Together));
        view.WaitForAssertion(() => Assert.Null(player.Music!.PianoPart));
        Assert.Equal(left.Count() + right.Count(), player.Music!.Notes.Count);
        Assert.Empty(await host.Store.GetPiecesAsync());
    }

    [Fact]
    public async Task FinishingFromBarTwoKeepsThePlayedArpeggioButDoesNotEstablishATempo()
    {
        await using var host = new ComponentHost();
        var choice = new TechniqueChoice(new Key(-1, true), ScaleKind.Arpeggio, 3, HandUse.Left, 1);
        await host.Store.SaveTrackAsync("technique-choice:arpeggios", choice);
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("drills/arpeggios");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var piece = view.FindComponent<Piece>().Instance;
        var player = view.FindComponent<PlayAlong>().Instance;
        var sheet = view.FindComponent<Sheet>().Instance.Mei;
        await view.InvokeAsync(() => piece.Chose(2));
        view.WaitForAssertion(() => Assert.Equal(2, player.Music!.Notes[0].Bar));
        var notes = player.Music!.Notes.Count;
        var wait = new WaitResult(notes, notes, notes, 0, 8) { StepNs = [.. Enumerable.Range(1, notes).Select(i => i * 400_000_000L)] };
        await view.InvokeAsync(() => player.OnStarting.InvokeAsync());
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(new(PlayMode.WaitForMe, null, wait, [], false, 3)));
        var saved = Assert.Single(await host.Store.GetPieceRunsAsync("drill-arpeggios")).Run;
        Assert.Equal(2, saved.From);
        Assert.False(saved.InTime);
        Assert.Equal(sheet, await host.Store.GetRunScoreAsync(saved.ScoreRevision!));
        Assert.Null(await host.Store.GetTrackAsync<TechniqueState>($"technique:arpeggios:{choice.Item("arpeggios").Id}:Left"));
        await host.Store.SaveTrackAsync("technique-choice:arpeggios", choice with { Key = new Key(2), Octaves = 1 });
        view.Dispose();
        nav.NavigateTo($"history?run={saved.Id}");
        var history = host.Context.Render<PracticeHistory>();
        history.WaitForElement("[data-action=review-details]").Click();
        history.WaitForAssertion(() => Assert.Equal(sheet, history.FindComponent<Sheet>().Instance.Mei));
    }

    [Fact]
    public async Task StandaloneWaitedScaleKeepsItsNotesWithoutTimedEvidence()
    {
        await using var host = new ComponentHost();
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var player = view.FindComponent<PlayAlong>().Instance;
        var notes = player.Music!.Notes.Count;
        var wait = new WaitResult(notes, notes, notes - 1, 1, 10);
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(new(PlayMode.WaitForMe, null, wait, [], false, 1)));
        var attempt = Assert.Single(await host.Store.GetAttemptsAsync(Today, "scale"));
        Assert.Equal("wait", attempt.Variant);
        Assert.Null(attempt.Tempo);
        Assert.Equal((notes - 1) / (double)notes, attempt.Headline);
        Assert.False(attempt.Clean);
    }

    [Theory]
    [InlineData("scales")]
    [InlineData("arpeggios")]
    public async Task TodayUsesTheKeysOnTheKeptPlanAndKeepsOtherChoicesSeparate(string drill)
    {
        await using var host = new ComponentHost();
        var choice = new TechniqueChoice(new Key(-4), ScaleKind.Major, 4, HandUse.Left, 1);
        await host.Store.SaveTrackAsync($"technique-choice:{drill}", choice);
        await host.Store.SetSettingAsync($"Technique.Through.{drill}", "on");
        var plan = DailyPlan.Build(Today, 20, 1, false) with { ScaleKey = new Key(2), ArpeggioKey = new Key(3) };
        await host.Store.SavePlanAsync(Today, JsonSerializer.Serialize(plan, Storage.PrimaStore.Json));
        var expected = TechniqueChoice.Today(drill, plan.ScaleKey, plan.ArpeggioKey, 1, 1, Today).Item(drill).Score;
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"drills/{drill}?from=today");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var player = view.FindComponent<PlayAlong>().Instance;
        Assert.Equal(expected.Key, player.Music!.Score.Key);
        Assert.Equal(expected.Expected().Select(n => n.Midi), player.Music.Notes.Select(n => n.Midi));
        await view.InvokeAsync(() => player.HandChanged.InvokeAsync(HandUse.Together));
        Assert.Equal(choice, await host.Store.GetTrackAsync<TechniqueChoice>($"technique-choice:{drill}"));
    }

    [Fact]
    public async Task StoppingTheCountInLetsYouRestartTheSamePassage()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true), clock: new SetClock());
        var view = host.Context.Render<SightRead>();
        await view.WaitForElement(".control-row-play .mu-primary").ClickAsync(new MouseEventArgs());
        var start = view.WaitForElement(".play-start:enabled");
        var player = view.FindComponent<PlayAlong>().Instance;
        var before = view.FindComponent<Sheet>().Instance.Mei;
        await start.ClickAsync(new MouseEventArgs());
        Assert.True(player.Running);
        await view.InvokeAsync(player.StopAndSaveAsync);
        // Play is back and waits to be pressed: the look doesn't count down again.
        view.WaitForAssertion(() => Assert.DoesNotContain("play-start-soon", view.Find(".play-start:enabled").ClassList));
        Assert.Equal(before, view.FindComponent<Sheet>().Instance.Mei);
        Assert.Empty(await host.Store.GetAttemptsAsync(Today));
    }

    [Fact]
    public async Task CompletingAWaitedPassageMovesTheSequenceButLeavesTheReadingTrackAlone()
    {
        await using var host = new ComponentHost();
        var view = host.Context.Render<SightRead>();
        await view.WaitForElement(".control-row-play .mu-primary").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.True(view.FindComponent<Piece>().Instance.Ready));
        var player = view.FindComponent<PlayAlong>().Instance;
        var first = MeiReader.Read(view.FindComponent<Sheet>().Instance.Mei);
        var count = first.Expected().Count;
        var wait = new WaitResult(count, count, count, 0, 10);
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(new(PlayMode.WaitForMe, null, wait, [], false, 1)));
        await view.WaitForElement(".play-foot [data-piano=go]").ClickAsync(new MouseEventArgs());
        var next = DayPassages.Next(ReadingState.Start.Spec, Today, 1, first.Key);
        view.WaitForAssertion(() => Assert.Equal(next.Score.Expected().Select(n => n.Midi), MeiReader.Read(view.FindComponent<Sheet>().Instance.Mei).Expected().Select(n => n.Midi)));
        Assert.Null(await host.Store.GetTrackAsync<ReadingState>("reading"));
        Assert.Empty(await host.Store.GetAttemptsAsync(Today, "passage"));
        var reopened = host.Context.Render<SightRead>();
        await reopened.WaitForElement(".control-row-play .mu-primary").ClickAsync(new MouseEventArgs());
        reopened.WaitForAssertion(() => Assert.Equal(view.FindComponent<Sheet>().Instance.Mei, reopened.FindComponent<Sheet>().Instance.Mei));
    }
}
