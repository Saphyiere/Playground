using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Routines;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;
using Key = Prima.Core.Music.Key;

namespace Prima.UI.Tests;

public class ExerciseRepeatTests
{
    private static async Task Play<T>(IRenderedComponent<T> view, TestPiano piano, SetClock clock, IEnumerable<int> notes) where T : IComponent
    {
        foreach (var note in notes)
        {
            clock.NowNs += 300_000_000;
            await view.InvokeAsync(() => piano.Play(note, clock.NowNs));
            await view.InvokeAsync(() => piano.Release(note, clock.NowNs + 100_000_000));
        }
    }

    [Fact]
    public async Task ChangeAndMoreShareOnePanelAndRepeatIsAvailableOnTheBar()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        await host.Store.SaveTrackAsync("technique-choice:scales", new TechniqueChoice(new Key(2), ScaleKind.Major, 1, HandUse.Together, 1));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForElement(".play-start:enabled");
        var original = view.FindComponent<Sheet>().Instance.Mei;
        await view.Find(".choice-change").ClickAsync(new MouseEventArgs());
        Assert.Single(view.FindAll(".play-more .key-piano"));
        Assert.Single(view.FindAll(".change-panel"));
        Assert.NotNull(view.Find(".play-more .play-click-alone"));
        Assert.NotNull(view.Find(".play-more [data-repeat=goal]"));
        Assert.NotEmpty(view.FindAll(".play-more .choice-pad"));
        await view.Find("[data-action=more]").ClickAsync(new MouseEventArgs());
        Assert.Empty(view.FindAll(".change-panel"));
        await view.Find(".play-bar [data-action=repeat]").ClickAsync(new MouseEventArgs());
        var player = view.FindComponent<PlayAlong>().Instance;
        Assert.Equal(RepeatGoal.Continuous, player.Repetition?.Rule.Goal);
        Assert.Equal("true", view.Find("[data-action=repeat]").GetAttribute("aria-checked"));
        Assert.False(player.Loop);
        Assert.False(player.Running);
        Assert.NotEqual(original, view.FindComponent<Sheet>().Instance.Mei);
        await view.Find("[data-action=more]").ClickAsync(new MouseEventArgs());
        Assert.Single(view.FindAll(".key-piano"));
        Assert.Equal("true", view.Find(".choice-change").GetAttribute("aria-expanded"));
        Assert.Equal("true", view.Find(".play-more [data-repeat=continuous]").GetAttribute("aria-pressed"));
        await view.Find(".change-done").ClickAsync(new MouseEventArgs());
        await view.Find(".play-bar [data-action=repeat]").ClickAsync(new MouseEventArgs());
        Assert.Null(player.Repetition);
        Assert.Equal(original, view.FindComponent<Sheet>().Instance.Mei);
        await view.Find("[data-action=more]").ClickAsync(new MouseEventArgs());
        await view.Find(".key-mode button:last-child").ClickAsync(new MouseEventArgs());
        var minor = new Key(-1, true);
        view.WaitForAssertion(() => Assert.Equal(minor, player.Music!.Score.Key));
        Assert.Equal(minor, view.FindComponent<KeyPiano>().Instance.Value);
        Assert.Equal(minor, Prima.Core.Music.MeiReader.Read(view.FindComponent<Sheet>().Instance.Mei).Key);
        await view.Find("[data-action=as-written]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.Equal(new Key(0), player.Music!.Score.Key));
    }

    [Fact]
    public async Task FivePerfectRunsPreviewTheNextKeyAndKeepTheCompletedCountUntilTheFirstNewNote()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var choice = new TechniqueChoice(Technique.Order[0], ScaleKind.Major, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync("technique-choice:scales", choice);
        await host.Store.SaveTrackAsync("repeat:drill-scales", new ExerciseRepeat(RepeatGoal.Consecutive, 5, After: AfterRepeat.NextKey));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        await view.WaitForElement(".play-start:enabled").ClickAsync(new MouseEventArgs());
        var player = view.FindComponent<PlayAlong>().Instance;
        var notes = choice.Item("scales").Right.Select(n => n.Midi).ToArray();
        var next = Technique.Order[1];
        await Play(view, piano, clock, notes.Take(1).Concat(Enumerable.Repeat(notes.Skip(1), 4).SelectMany(n => n)));
        var guide = view.Find(".key-progress");
        Assert.Equal("4", guide.QuerySelector("[role=progressbar]")!.GetAttribute("aria-valuenow"));
        Assert.Equal(next.Fifths.ToString(), guide.GetAttribute("data-next-fifths"));
        Assert.Equal(next.Minor, guide.HasAttribute("data-next-minor"));
        host.Browser.DrawsPieces = false;
        await Play(view, piano, clock, notes.Skip(1));
        view.WaitForAssertion(() => Assert.Equal(next, player.Music?.Score.Key));
        Assert.False(player.Running);
        Assert.Empty(view.FindAll(".play-start,.piece-wait,.summary"));
        Assert.Single(view.FindAll(".play-bar [data-explain=stop]"));
        Assert.Equal("5", view.Find(".key-progress [role=progressbar]").GetAttribute("aria-valuenow"));
        var sheet = view.FindComponent<Sheet>().Instance;
        await view.InvokeAsync(() => sheet.Progress(1, 1, "done"));
        view.WaitForAssertion(() => Assert.True(player.Running));
        Assert.Equal("5", view.Find(".key-progress [role=progressbar]").GetAttribute("aria-valuenow"));
        Assert.Equal(0, player.Repetition!.Progress);
        await Play(view, piano, clock, [player.Music!.Notes[0].Midi]);
        Assert.Equal("0", view.Find(".key-progress [role=progressbar]").GetAttribute("aria-valuenow"));
        Assert.Equal(Technique.Order[2].Fifths.ToString(), view.Find(".key-progress").GetAttribute("data-next-fifths"));
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.Single(view.FindAll(".play-start:enabled"));
    }

    [Fact]
    public async Task TwoPerfectScalesShareOneTonicAndContinueWithTheNextKey()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var choice = new TechniqueChoice(new Key(0), ScaleKind.Major, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync("technique-choice:scales", choice);
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForElement(".play-start:enabled");
        await Choosing.Tap(view, "[data-repeat=goal]");
        await Choosing.Tap(view, "[data-repeat-after=NextKey]");
        await Choosing.Tap(view, ".change-done");
        var player = view.FindComponent<PlayAlong>().Instance;
        var notes = choice.Item("scales").Right.Select(n => n.Midi).ToList();
        await view.Find(".play-start").ClickAsync(new MouseEventArgs());
        await Play(view, piano, clock, notes.SkipLast(1));
        Assert.Equal(0, player.Repetition!.Progress);
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        Assert.Equal(notes[^1], registry.DrillAnswer!(true)[0][0]);
        await Play(view, piano, clock, notes.TakeLast(1));
        var set = player.Repetition!;
        Assert.Equal(1, set.Progress);
        Assert.Equal(notes[1], registry.DrillAnswer!(true)[0][0]);
        await Play(view, piano, clock, notes.Skip(1));
        view.WaitForAssertion(() => Assert.True(player.Running && player.Music?.Score.Key == Technique.Order[1]));
        Assert.Equal(2, set.Progress);
        Assert.Equal(0, player.Repetition!.Progress);
        Assert.Equal(PlayMode.WaitForMe, player.Mode);
        Assert.Equal(Technique.Order[1].TonicPitchClass, registry.DrillAnswer!(true)[0][0] % 12);
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.False(player.Running);
        Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "scale"));
    }

    [Theory]
    [InlineData("scales", 1, HandUse.Right)]
    [InlineData("scales", 3, HandUse.Together)]
    [InlineData("arpeggios", 1, HandUse.Left)]
    [InlineData("arpeggios", 4, HandUse.Together)]
    public async Task TimedRepeatsKeepThePulseAndStopAtTheRequestedTonic(string drill, int octaves, HandUse hands)
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var choice = new TechniqueChoice(new Key(0), ScaleKind.Major, octaves, hands, 1);
        await host.Store.SaveTrackAsync($"technique-choice:{drill}", choice);
        await host.Store.SaveTrackAsync($"repeat:drill-{drill}", new ExerciseRepeat(RepeatGoal.Consecutive, 2, Timing: true));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"drills/{drill}");
        var view = host.Context.Render<TechniquePractice>();
        await view.WaitForElement(".play-start:enabled").ClickAsync(new MouseEventArgs());
        var player = view.FindComponent<PlayAlong>().Instance;
        var session = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
        var single = player.Music!.Notes;
        var one = single.Where(n => n.Staff == single[0].Staff).Select(n => n.Midi).ToList();
        var expected = session.Expected.GroupBy(n => n.Beat).Take(one.Count * 2 - 1).ToArray();
        var printed = Prima.Core.Music.MeiReader.Read(view.FindComponent<Sheet>().Instance.Mei);
        Assert.True(printed.Bars[1].RepeatStart);
        Assert.True(printed.Bars[^1].RepeatEnd);
        var written = printed.Performed(printed.PlayOrder()).Where(n => n.Staff == single[0].Staff).ToList();
        Assert.Equal(expected.Select(g => g.First().Midi), written.Select(n => n.Midi));
        Assert.Equal(expected.Select(g => g.Key), written.Select(n => (n.Tick - written[0].Tick) / (double)printed.Meter.BeatTicks));
        Assert.Equal(expected.Select(g => g.First().Beats), written.Select(n => n.Length / (double)printed.Meter.BeatTicks));
        var path = host.Browser.CursorPaths[^1];
        Assert.Equal(1, path.GetProperty("introBars").GetInt32());
        var events = path.GetProperty("events").EnumerateArray().ToList();
        var closing = Assert.Single(events, e => e[1].GetString() == single[^1].WrittenId);
        Assert.Equal(printed.Bars.Count - 1, closing[0].GetInt32());
        var lastBar = path.GetProperty("bars")[closing[0].GetInt32()];
        Assert.Equal(lastBar[2].GetDouble(), closing[2].GetDouble() + expected[0].First().Beats);
        Assert.DoesNotContain(printed.Bars[^1].Voices.SelectMany(v => v.Events), e => e is Prima.Core.Music.Rest);
        Assert.Equal(one.Concat(one.Skip(1)), expected.Select(g => g.First().Midi));
        Assert.Single(expected.Zip(expected.Skip(1), (a, b) => b.Key - a.Key).Distinct());
        foreach (var chord in expected)
        {
            clock.NowNs = session.TimeAt(chord.Key);
            foreach (var n in chord)
            {
                await view.InvokeAsync(() => piano.Play(n.Midi, clock.NowNs));
                await view.InvokeAsync(() => piano.Release(n.Midi, session.TimeAt(n.Beat + n.Beats) - 20_000_000));
            }
        }
        clock.NowNs += 400_000_000;
        view.WaitForAssertion(() => Assert.False(player.Running));
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.Equal(2, player.Repetition!.Progress);
        var outcome = view.FindComponent<PlaySummary>().Instance.Outcome!;
        Assert.Null(outcome.Loop);
        Assert.Equal(2, outcome.TimesThrough);
        Assert.Equal(single.Count, outcome.InTime!.Right);
        Assert.Equal(0, outcome.InTime.LetGoEarly);
        Assert.Equal(single.Count, outcome.Judged.Count);
        Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, drill == "scales" ? "scale" : "arpeggio"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ANewTimedKeyStartsAfterItsOwnSheetIsReadyUnlessStopped(bool stopDuringChange)
    {
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true), clock: clock);
        host.Browser.DrawsPieces = false;
        var choice = new TechniqueChoice(new Key(0), ScaleKind.Major, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync("technique-choice:scales", choice);
        await host.Store.SaveTrackAsync("repeat:drill-scales", new ExerciseRepeat(RepeatGoal.Consecutive, 1, true, AfterRepeat.NextKey));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForElement(".play-start");
        var sheet = view.FindComponent<Sheet>().Instance;
        await view.InvokeAsync(() => sheet.Progress(1, 1, "done"));
        await view.Find(".play-start:enabled").ClickAsync(new MouseEventArgs());
        var player = view.FindComponent<PlayAlong>().Instance;
        var sessions = host.Context.Services.GetRequiredService<SessionRegistry>();
        var run = sessions.Current!;
        var notes = run.Expected.Take(15).Select(n => new PlayedNote(n.Midi, run.TimeAt(n.Beat), run.TimeAt(n.Beat + n.Beats), 80)).ToList();
        await view.InvokeAsync(() => run.Perform(notes));
        view.WaitForAssertion(() => Assert.Equal(Technique.Order[1], player.Music?.Score.Key));
        Assert.False(player.Running);
        Assert.Empty(view.FindAll(".play-start,.piece-wait,.summary"));
        if (stopDuringChange) await view.Find(".play-bar [data-explain=stop]").ClickAsync(new MouseEventArgs());
        await view.InvokeAsync(() => sheet.Progress(1, 1, "done"));
        await view.InvokeAsync(() => sheet.Painted(1));
        if (stopDuringChange)
        {
            view.WaitForElement(".play-start:enabled");
            Assert.False(player.Running);
            Assert.Empty(view.FindAll(".key-progress"));
            Assert.False(sessions.Playing);
            return;
        }
        view.WaitForAssertion(() => Assert.True(player.Running));
        Assert.NotSame(run, sessions.Current);
        Assert.Equal("1", view.Find(".key-progress [role=progressbar]").GetAttribute("aria-valuenow"));
        Assert.Equal(Technique.Order[1].TonicPitchClass, sessions.Current!.Expected[0].Midi % 12);
        await view.InvokeAsync(player.StopAndSaveAsync);
    }

    [Fact]
    public async Task LateProgressOnThePreviousKeyCannotConsumeTheAutomaticStart()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true), clock: new SetClock());
        host.Browser.DrawsPieces = false;
        var session = new RoutineSession(host.Context.Services.GetRequiredService<RoutineService>());
        var first = new Key(0);
        var second = new Key(1);
        var keys = new HostKeys([first, second], first, first, k => k.Name);
        Key? requested = null;
        var rule = new ExerciseRepeat(RepeatGoal.Completed, 1, After: AfterRepeat.NextKey);
        await host.Store.SaveTrackAsync("repeat:drill-scales", rule);
        string Music(Key key) => Prima.Core.Music.MeiWriter.Write(Technique.Scale(key, ScaleKind.Major, 1, HandUse.Right).Score);
        var view = host.Context.Render<Piece>(p => p.Add(c => c.Id, "drill-scales").Add(c => c.HostMusic, Music(first))
            .Add(c => c.HostKey, keys).Add(c => c.GeneratedTitle, "Scales").Add(c => c.OpensInPractice, true)
            .Add(c => c.Sessions, false).Add(c => c.RepeatSession, session).Add(c => c.HostKeyChanged, key => { requested = key; }));
        view.WaitForElement(".play-start");
        var player = view.FindComponent<PlayAlong>().Instance;
        var sheet = view.FindComponent<Sheet>().Instance;
        session.Repeats!.Add(new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(1, 1, 1, 0, 1), [], false, 1));
        await view.InvokeAsync(() => player.OnGoal.InvokeAsync());
        Assert.Equal(second, requested);
        await view.InvokeAsync(() => sheet.Progress(1, 1, "done"));
        Assert.False(player.Running);
        view.Render(p => p.Add(c => c.HostKey, keys with { Now = second }).Add(c => c.HostMusic, Music(second)));
        view.WaitForAssertion(() => Assert.Equal(second, player.Music?.Score.Key));
        Assert.False(player.Running);
        await view.InvokeAsync(() => sheet.Progress(1, 1, "done"));
        view.WaitForAssertion(() => Assert.True(player.Running));
        await view.InvokeAsync(player.StopAndSaveAsync);
    }

    [Fact]
    public async Task ContinuousPracticeDoesNotStopAtFiveAndSavingTheOptionDoesNotAutoplay()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var choice = new TechniqueChoice(new Key(0), ScaleKind.Arpeggio, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync("technique-choice:arpeggios", choice);
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/arpeggios");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForElement(".play-start:enabled");
        await Choosing.Tap(view, "[data-repeat=continuous]");
        await Choosing.Tap(view, ".change-done");
        var player = view.FindComponent<PlayAlong>().Instance;
        var notes = choice.Item("arpeggios").Right.Select(n => n.Midi).ToList();
        await view.Find(".play-start").ClickAsync(new MouseEventArgs());
        await Play(view, piano, clock, notes.Take(1).Concat(Enumerable.Repeat(notes.Skip(1), 10).SelectMany(n => n)));
        Assert.Equal(10, player.Repetition!.Progress);
        Assert.True(player.Running);
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.False(player.Running);
        Assert.Equal(10, view.FindComponent<PlaySummary>().Instance.Outcome!.TimesThrough);
        await view.Find("[data-hand=left]").ClickAsync(new MouseEventArgs());
        Assert.Equal(0, player.Repetition.Progress);
        Assert.Single(view.FindAll(".play-start:enabled"));
        view.Dispose();
        var reopened = host.Context.Render<TechniquePractice>();
        reopened.WaitForElement(".play-start:enabled");
        var bar = reopened.FindComponent<PlayAlong>().Instance;
        Assert.Equal(RepeatGoal.Continuous, bar.Repetition?.Rule.Goal);
        Assert.False(bar.Running);
    }

    [Fact]
    public async Task HanonBookKeepsTheStudyUntilTwoPerfectRunsAndStartsTheFollowingStudy()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        await host.Store.SaveTrackAsync("hanon:book", new HanonPlace(1));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("routines/hanon/book");
        var view = host.Context.Render<HanonCourse>(p => p.Add(c => c.Mode, "book"));
        view.WaitForElement(".play-start:enabled");
        await Choosing.Tap(view, "[data-repeat=goal]");
        await Choosing.Tap(view, "[data-repeat-after=NextExercise]");
        await Choosing.Tap(view, ".change-done");
        var player = view.FindComponent<PlayAlong>().Instance;
        var sessions = host.Context.Services.GetRequiredService<SessionRegistry>();
        await view.Find(".play-start").ClickAsync(new MouseEventArgs());
        for (var i = 0; i < 2; i++)
        {
            var run = sessions.Current!;
            Assert.Equal(1, (await host.Store.GetTrackAsync<HanonPlace>("hanon:book"))!.Number);
            var notes = run.Expected.Select(n => new PlayedNote(n.Midi, run.TimeAt(n.Beat), run.TimeAt(n.Beat + n.Beats), 80)).ToList();
            await view.InvokeAsync(() => run.Perform(notes));
            view.WaitForAssertion(() => Assert.True(sessions.Playing && sessions.Current != run));
        }
        Assert.Equal(2, (await host.Store.GetTrackAsync<HanonPlace>("hanon:book"))!.Number);
        var following = view.FindComponent<PlayAlong>().Instance;
        Assert.NotSame(player, following);
        Assert.Equal(2, following.Repetition!.Rule.Count);
        Assert.Equal(0, following.Repetition.Progress);
        await view.InvokeAsync(following.StopAndSaveAsync);
        Assert.Equal(2, (await host.Store.GetTrackAsync<HanonPlace>("hanon:book"))!.Number);
    }

    [Fact]
    public void TimingIsOptionalAndExtraKeysOrSeparatedChordsSpoilPerfection()
    {
        var notes = new ExerciseSet(new ExerciseRepeat(RepeatGoal.Perfect), false);
        var timed = new ExerciseSet(new ExerciseRepeat(RepeatGoal.Perfect, Timing: true), false);
        var off = new PassageResult([new NoteResult("a", 60, 1, Outcome.Right, Band: Band.Off)], 0, 0, 0, 0, 0, true, null, 0, new Dictionary<int, int>(), null);
        var run = new PlayOutcome(PlayMode.InTime, off, null, [], false, 1);
        notes.Add(run);
        timed.Add(run);
        Assert.Equal(1, notes.Progress);
        Assert.Equal(0, timed.Progress);
        notes.Add(run with { InTime = off with { Extra = 1 } });
        notes.Add(new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(2, 2, 2, 0, 1) { Apart = 1 }, [], false, 1));
        Assert.Equal(1, notes.Progress);
    }

    [Fact]
    public async Task ABarLoopPausesTheExerciseGoalAndStopNeverAdvances()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        await host.Store.SaveTrackAsync("repeat:drill-scales", new ExerciseRepeat(RepeatGoal.Completed, 1, After: AfterRepeat.NextKey));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForElement(".play-start:enabled");
        var player = view.FindComponent<PlayAlong>().Instance;
        var first = player.Music!.Score.Key;
        var repeatSheet = view.FindComponent<Sheet>().Instance.Mei;
        await view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs());
        Assert.Null(player.Repetition);
        Assert.NotEqual(repeatSheet, view.FindComponent<Sheet>().Instance.Mei);
        Assert.Equal(1, player.Music!.LoopBars);
        await view.Find(".play-start").ClickAsync(new MouseEventArgs());
        await Play(view, piano, clock, player.Music.Notes.Take(18).Select(n => n.Midi));
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.True(view.FindComponent<PlaySummary>().Instance.Outcome!.Passes.Count > 0);
        await view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs());
        Assert.Equal(0, player.Repetition!.Progress);
        Assert.Equal(repeatSheet, view.FindComponent<Sheet>().Instance.Mei);
        await view.Find(".play-start").ClickAsync(new MouseEventArgs());
        await Play(view, piano, clock, player.Music.Notes.Take(2).Select(n => n.Midi));
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.False(player.Running);
        Assert.Equal(0, player.Repetition.Progress);
        Assert.Equal(first, player.Music.Score.Key);
    }

    [Fact]
    public async Task RoutineWaitsForTwoPerfectPerformancesEvenAfterTimeAndThenOpensTheNextActivity()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var routines = host.Context.Services.GetRequiredService<RoutineService>();
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        var first = OwnRoutines.Activity(ExerciseCatalogue.Option("five")!);
        var second = OwnRoutines.Activity(ExerciseCatalogue.Option("scales")!);
        var mine = await routines.MakeAsync("Set", [first, second]);
        var edit = host.Context.Render<Routine>(p => p.Add(c => c.Revision, mine.Revision));
        await edit.WaitForElement("[data-action=routine-edit]").ClickAsync(new MouseEventArgs());
        var row = $"[data-routine-item='{first.Recipe.Id}'] ";
        await edit.Find(row + "[data-repeat=goal]").ClickAsync(new MouseEventArgs());
        await edit.Find(row + "[data-repeat-after=NextExercise]").ClickAsync(new MouseEventArgs());
        var saved = (await routines.GetDefinitionAsync(mine.Revision))!;
        Assert.Equal(new ExerciseRepeat(RepeatGoal.Consecutive, 2, After: AfterRepeat.NextExercise), saved.Items[0].Repeat);
        Assert.Null(saved.Items[1].Repeat);
        edit.Dispose();

        var day = (await routines.DayAsync(mine.Revision))!;
        var execution = await routines.BeginExecutionAsync(day.Id, first.Recipe.Id);
        await routines.CheckpointAsync(execution.Id, 600);
        nav.NavigateTo($"exercises/five?execution={execution.Id}");
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        view.WaitForElement(".play-start:enabled");
        await view.Find("[data-hand=right]").ClickAsync(new MouseEventArgs());
        await view.Find("[data-mode=wait]").ClickAsync(new MouseEventArgs());
        var player = view.FindComponent<PlayAlong>().Instance;
        var notes = player.Music!.Notes.Select(n => n.Midi).ToList();
        await view.Find(".play-start").ClickAsync(new MouseEventArgs());
        await Play(view, piano, clock, notes.Prepend(30));
        view.WaitForAssertion(() => Assert.True(player.Running && player.Repetition?.Attempts == 1));
        Assert.Equal(0, player.Repetition!.Progress);
        Assert.Equal(RoutineItemState.InProgress, (await routines.GetExecutionAsync(execution.Id))!.State);
        await Play(view, piano, clock, notes);
        view.WaitForAssertion(() => Assert.True(player.Running && player.Repetition.Progress == 1));
        await Play(view, piano, clock, notes);
        view.WaitForAssertion(() => Assert.Contains("drills/scales?execution=", nav.Uri));
        Assert.Equal(RoutineItemState.Done, (await routines.GetExecutionAsync(execution.Id))!.State);
        Assert.Equal(3, (await routines.GetExecutionAsync(execution.Id))!.CompletedPasses);
        view.Dispose();
        var next = host.Context.Render<TechniquePractice>();
        next.WaitForAssertion(() => Assert.True(next.FindComponent<PlayAlong>().Instance.Running));
        var nextPlayer = next.FindComponent<PlayAlong>().Instance;
        Assert.Equal(saved.Items[0].Repeat, nextPlayer.Repetition?.Rule);
        Assert.Equal(0, nextPlayer.Repetition!.Progress);
        await next.InvokeAsync(nextPlayer.StopAndSaveAsync);
        Assert.Null(await host.Store.GetTrackAsync<ExerciseRepeat>("repeat:drill-scales"));
    }

    [Theory]
    [InlineData(RepeatGoal.Consecutive, 1)]
    [InlineData(RepeatGoal.Perfect, 2)]
    [InlineData(RepeatGoal.Completed, 3)]
    public async Task AMistakeResetsOnlyConsecutiveGoals(RepeatGoal goal, int credit)
    {
        var set = new ExerciseSet(new ExerciseRepeat(goal, 4), false);
        var correct = new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(2, 2, 2, 0, 1), [], false, 1);
        set.Add(correct);
        set.Add(correct with { Wait = new WaitResult(2, 2, 1, 1, 1) });
        set.Add(correct);
        set.Add(correct with { Stopped = true });
        set.Add(correct with { Loop = (1, 2) });
        set.Add(correct with { Wait = new WaitResult(1, 2, 1, 0, 1) });
        Assert.Equal(3, set.Attempts);
        Assert.Equal(credit, set.Progress);
        Assert.False(set.Reached);
    }
}
