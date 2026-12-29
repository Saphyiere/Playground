using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Storage;

namespace Prima.UI.Tests;

/// <summary>
/// The play bar's Loop, on every screen that has the bar: a run that goes round the music's bars until Stop; an exercise through
/// its keys; and a drill's sets one after another.
/// </summary>
public class LoopTests
{
    // Two bars that go round (C D, E F, in halves) and a closing whole note.
    private static Score TwoBarsAndAClose()
    {
        static Notes N(string id, int start, int length, Step step) => new(id, start, length, [new Tone(id, new Spelled(step, 0, 4))]);
        return new Score(new Prima.Core.Music.Key(0), new Meter(4, 4),
        [
            new Bar(1, [new Voice(1, [N("a", 0, Ticks.Half, Step.C), N("b", Ticks.Half, Ticks.Half, Step.D)])]),
            new Bar(2, [new Voice(1, [N("c", 0, Ticks.Half, Step.E), N("d", Ticks.Half, Ticks.Half, Step.F)])]),
            new Bar(3, [new Voice(1, [N("e", 0, Ticks.Whole, Step.C)])]),
        ]);
    }

    private static string Readout(IRenderedComponent<PlayAlong> bar, string label) =>
        bar.FindAll(".play-bar .mu-readout").FirstOrDefault(r => r.QuerySelector(".mu-readout-label")?.TextContent.Trim() == label)?.QuerySelector(".mu-readout-value")?.TextContent.Trim() ?? "";

    [Fact]
    public void Music_goes_round_its_round_each_time_a_pass()
    {
        var score = TwoBarsAndAClose();
        var music = new PlayMusic(score, score.Expected()) { Round = [0, 1] };

        var looped = music.Looped(3);

        Assert.Equal([0, 1, 0, 1, 0, 1], looped.Order);
        Assert.Equal(2, looped.LoopBars);
        Assert.Equal([60, 62, 64, 65, 60, 62, 64, 65, 60, 62, 64, 65], looped.Notes.Select(n => n.Midi));
        Assert.Equal(12, looped.Notes.Select(n => n.Id).Distinct().Count());
        Assert.Equal(Enumerable.Range(0, 12).Select(i => i * (long)Ticks.Half), looped.Notes.Select(n => n.Tick));
        // One hand's notes stay that hand's; with no round named, all of it goes round.
        var oneNote = new PlayMusic(score, [.. score.Expected().Where(n => n.Midi == 62)]) { Round = [0, 1] };
        Assert.Equal([62, 62], oneNote.Looped(2).Notes.Select(n => n.Midi));
        Assert.Equal([0, 1, 2, 0, 1, 2], new PlayMusic(score, score.Expected()).Looped(2).Order);
        // Half an hour's worth at the tempo, within what a run can carry: 8 beats a time round at 60 is 225 times.
        Assert.Equal(225, music.TimesRound(60));
        Assert.Equal(600, music.TimesRound(240));
    }

    [Fact]
    public async Task The_bars_loop_goes_round_the_music_without_its_close_until_stop()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var score = TwoBarsAndAClose();
        var sheet = host.Context.Render<Sheet>(p => p.Add(c => c.Mei, MeiWriter.Write(score)));
        var (finished, told) = (new List<PlayOutcome>(), new List<bool>());
        var view = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "loop-test").Add(c => c.Music, new PlayMusic(score, score.Expected()) { Round = [0, 1] })
            .Add(c => c.SheetOf, () => sheet.Instance).Add(c => c.Tempo, 60).Add(c => c.Ask, PlayMode.WaitForMe).Add(c => c.ShowLoop, true)
            .Add(c => c.LoopChanged, on => told.Add(on)).Add(c => c.OnFinished, how => finished.Add(how)));
        view.WaitForAssertion(() => Assert.Equal(PlayMode.WaitForMe, view.Instance.Mode));

        // Off to start with: its key lights it, the screen is told, and it's kept for the screen.
        Assert.False(view.Instance.Looping);
        Assert.Equal("false", view.Find(".play-loop .play-mode-option").GetAttribute("aria-checked"));
        await view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.Equal("true", view.Find(".play-loop .play-mode-option").GetAttribute("aria-checked")));
        Assert.Equal([true], told);
        Assert.Equal("on", (await host.Store.GetSettingsAsync())[PlayAlong.LoopKeyOf("loop-test")]);

        // Twice round and into a third: C D E F, C D E F, C. After F comes C again, never the close's long note.
        await view.InvokeAsync(() => view.Instance.Start());
        foreach (var midi in new[] { 60, 62, 64, 65, 60, 62, 64, 65, 60 })
        {
            clock.NowNs += 300_000_000;
            piano.Play(midi, clock.NowNs);
        }
        view.WaitForAssertion(() => Assert.Equal("3", Readout(view, "Pass")));
        Assert.Equal("4/4", Readout(view, "Last pass"));
        Assert.True(view.Instance.Running);

        // Stop is the way out: the run is its last pass played to its end, with every pass counted.
        await view.InvokeAsync(view.Instance.Stop);
        view.WaitForAssertion(() => Assert.Single(finished));
        Assert.Equal((1, 2), finished[0].Loop);
        Assert.Equal([(4, 4), (4, 4)], finished[0].Passes.Select(p => (p.Right, p.Notes)));
        Assert.Equal(4, finished[0].Wait!.Notes);
        Assert.False(view.Instance.Running);

        // The bar opened again on that screen is looping from the start, and says so.
        var again = new List<bool>();
        var reopened = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "loop-test").Add(c => c.Music, new PlayMusic(score, score.Expected())).Add(c => c.SheetOf, () => sheet.Instance)
            .Add(c => c.ShowLoop, true).Add(c => c.LoopChanged, on => again.Add(on)));
        reopened.WaitForAssertion(() => Assert.True(reopened.Instance.Looping));
        Assert.Equal([true], again);
        // A screen that doesn't offer it never loops, whatever was kept.
        var without = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "loop-test").Add(c => c.Music, new PlayMusic(score, score.Expected())).Add(c => c.SheetOf, () => sheet.Instance));
        without.WaitForAssertion(() => Assert.NotEmpty(without.FindAll("[data-piano='go']")));
        Assert.False(without.Instance.Looping);
        Assert.Empty(without.FindAll(".play-loop"));
    }

    [Fact]
    public async Task In_time_a_looped_run_is_its_last_pass_with_that_passes_own_keys()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        await host.Store.SetSettingAsync(PlayAlong.LoopKeyOf("loop-time"), "on");
        var score = TwoBarsAndAClose();
        var sheet = host.Context.Render<Sheet>(p => p.Add(c => c.Mei, MeiWriter.Write(score)));
        var finished = new List<PlayOutcome>();
        var view = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "loop-time").Add(c => c.Music, new PlayMusic(score, score.Expected()) { Round = [0, 1] })
            .Add(c => c.SheetOf, () => sheet.Instance).Add(c => c.Tempo, 60).Add(c => c.Ask, PlayMode.InTime).Add(c => c.ShowLoop, true).Add(c => c.OnFinished, how => finished.Add(how)));
        view.WaitForAssertion(() => Assert.True(view.Instance.Looping));

        await view.InvokeAsync(() => view.Instance.Start());
        var run = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
        // The run is the round many times over: half an hour's worth at 60.
        Assert.Equal(225 * 4, run.Expected.Count);
        // Two passes played on the beat, the second with a wrong key for its last note, and the third's first note.
        foreach (var (note, i) in run.Expected.Take(9).Select((n, i) => (n, i)))
        {
            var at = run.TimeAt(note.Beat);
            var midi = i == 7 ? note.Midi + 1 : note.Midi;
            clock.NowNs = at;
            piano.Play(midi, at);
            clock.NowNs = at + 400_000_000;
            piano.Release(midi, clock.NowNs);
        }
        await view.InvokeAsync(view.Instance.Stop);
        view.WaitForAssertion(() => Assert.Single(finished));

        var how = finished[0];
        Assert.Equal((1, 2), how.Loop);
        Assert.Equal([(4, 4), (3, 4)], how.Passes.Select(p => (p.Right, p.Notes)));
        // The result is the second pass, and its keys are that pass's four, not the nine played.
        Assert.Equal((3, 4), (how.InTime!.Right, how.InTime.Expected));
        Assert.Equal(9, how.Played.Count);
        Assert.Equal([60, 62, 64, 66], how.Judged.Select(k => k.Midi));
    }

    // An exercise's screen is practice mode with its options: through the keys is the exercise's, and it loops as a piece does
    // (the owner, 3 December 2026: "the piece itself should get updated to be every single key ... looping and all that stuff
    // should be the same").
    [Fact]
    public async Task An_exercise_goes_through_its_keys_and_loops_as_a_piece_does()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        PlayMusic Music() => view.FindComponent<PlayAlong>().Instance.Music!;
        // The keys' names over the music, as it's engraved, in order.
        string[] Named() => [.. System.Text.RegularExpressions.Regex.Matches(view.FindComponent<Sheet>().Instance.Mei, "<dir [^>]*>([^<]+)</dir>").Select(m => m.Groups[1].Value)];

        // As it opens: the pattern's two bars and its close.
        Assert.Equal(3, Music().Score.Bars.Count);

        // Through the keys: every key's two bars one after another, and the last key's close; kept for the exercise.
        await Choosing.Tap(view, ".exercise-through");
        view.WaitForAssertion(() => Assert.Equal(Technique.Order.Count * 2 + 1, Music().Score.Bars.Count));
        Assert.Equal(Technique.Order.Select(k => k.Name), Named());
        Assert.True((await host.Store.GetTrackAsync<ExerciseChoice>("exercise:five"))!.Through);
        Assert.Contains("Through the keys", Choosing.Facts(view));
        // From another key, it starts there and comes round to the key before.
        await Choosing.ChooseKey(view, "A minor");
        view.WaitForAssertion(() => Assert.Equal("A minor", Named()[0]));
        Assert.Equal("C major", Named()[^1]);

        // Loop is practice mode's: the bar chosen goes round, the music as it's written.
        await Choosing.Tap(view, ".change-done");
        await view.InvokeAsync(() => view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs()));
        view.WaitForAssertion(() => Assert.Equal(1, Music().LoopBars));
        Assert.DoesNotContain("rptstart", view.FindComponent<Sheet>().Instance.Mei);

        // Off again, and one key alone.
        await view.InvokeAsync(() => view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs()));
        await Choosing.Tap(view, ".exercise-through");
        view.WaitForAssertion(() => Assert.Equal(3, Music().Score.Bars.Count));
    }

    [Fact]
    public async Task A_family_goes_through_its_keys_as_its_variations_are_chosen()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "thumb-three"));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        PlayMusic Music() => view.FindComponent<PlayAlong>().Instance.Music!;
        string[] Named() => [.. System.Text.RegularExpressions.Regex.Matches(view.FindComponent<Sheet>().Instance.Mei, "<dir [^>]*>([^<]+)</dir>").Select(m => m.Groups[1].Value)];

        // The thumb under three fingers: three bars and the close, through the ten keys where it lands on white ones.
        await Choosing.Tap(view, ".exercise-through");
        view.WaitForAssertion(() => Assert.Equal(10 * 3 + 1, Music().Score.Bars.Count));
        // Only those ten are on the piano: of the major keys, C, D, E, G and A; in F and B the thumb would land on a black key.
        await Choosing.OpenChange(view);
        Assert.Equal(["C major", "D major", "E major", "F: not offered", "G major", "A major", "B: not offered"], view.FindAll(".key-piano-white").Select(k => k.GetAttribute("aria-label")));
        foreach (var name in new[] { "A minor", "G major", "D major" })
        {
            await Choosing.ChooseKey(view, name);
            view.WaitForAssertion(() => Assert.Equal(name, view.Find(".play-foot .exercise-key").TextContent));
        }
        view.WaitForAssertion(() => Assert.Equal(["D major", "E minor", "D minor", "A major", "G minor", "E major", "C minor", "C major", "A minor", "G major"], Named()));

        // Under two fingers it would land on F♯ in D: those have six keys of their own, and the key goes back to the first. The
        // run through them is what's chosen: four bars in two to a key, and the close.
        await Choosing.Tap(view, "[data-variation=under] button[aria-label='2 fingers']");
        view.WaitForAssertion(() => Assert.Equal("C major", view.Find(".play-foot .exercise-key").TextContent));
        view.WaitForAssertion(() => Assert.Equal(["C major", "A minor", "G major", "F major", "E minor", "B minor"], Named()));
        Assert.Equal(6 * 4 + 1, Music().Score.Bars.Count);
        Assert.Equal(new Meter(2, 4), Music().Score.Meter);
        Assert.Equal("D: not offered", view.FindAll(".key-piano-white")[1].GetAttribute("aria-label"));
        var kept = await host.Store.GetTrackAsync<ExerciseChoice>("exercise:thumb-three");
        Assert.Equal(("under=2", true, 0, false), (kept!.Variation, kept.Through, kept.Fifths, kept.Minor));
        view.Dispose();

        // It opens again as it was left: under two, through its six keys.
        var again = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "thumb-three"));
        again.WaitForAssertion(() =>
        {
            Assert.Equal(25, again.FindComponent<PlayAlong>().Instance.Music?.Score.Bars.Count);
            Assert.Equal(2, again.FindAll(".choice-card .choice-fact").Count);
        });
        await Choosing.OpenChange(again);
        Assert.Equal("true", again.Find(".exercise-through").GetAttribute("aria-pressed"));
        var options = again.FindAll("[data-variation='under'] .choice-pad");
        Assert.True(options.Count > 1 && options[0].GetAttribute("aria-pressed") == "true");
    }

    [Fact]
    public async Task Every_exercise_to_play_has_its_key_and_the_loop()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        // Cover each numbered-study player here. HanonTests checks all sixty scores
        // and their key and hand combinations without mounting thousands of SVG notes.
        foreach (var exercise in Exercises.All.Where(e => e.Kind == ExerciseKind.Played && e.HanonNumber is null or 1 or 39 or 41 or 52 or 60))
        {
            var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, exercise.Id));
            view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
            // Its card in the foot, with Change, where there's a key or a variation to choose: the hands are the bar's.
            var card = Exercises.KeysOf(exercise).Count > 1 || ExerciseFamilies.Of(exercise.Id) is not null;
            view.WaitForAssertion(() => Assert.Equal(card, view.FindAll(".play-foot .choice-change").Any()));
            if (card)
            {
                await Choosing.OpenChange(view);
                Assert.Equal(Exercises.KeysOf(exercise).Count > 1, view.FindAll(".key-piano").Any());
                Assert.Equal(exercise.HanonNumber is null, view.FindAll(".exercise-through").Any());
                if (exercise.HanonNumber is not null && Exercises.KeysOf(exercise).Count > 1)
                    Assert.Single(view.FindAll("a[href*='routines/hanon/keys?study=']"));
            }
            Assert.Single(view.FindAll(".play-loop"));
            view.Dispose();
        }
    }

    [Fact]
    public async Task Scales_go_through_the_keys_and_loop_too()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        PlayMusic Music() => view.FindComponent<PlayAlong>().Instance.Music!;
        var one = Music().Score.Bars.Count;
        var first = Technique.Order.ToList().IndexOf(Music().Score.Key);

        // Through the keys: every key's scale one after another, each named, from the key chosen.
        await Choosing.Tap(view, ".exercise-through");
        view.WaitForAssertion(() => Assert.Equal(Technique.Order.Count * one, Music().Score.Bars.Count));
        var keys = Technique.Order.Skip(first).Concat(Technique.Order.Take(first));
        var tonics = Music().Notes.GroupBy(n => (n.Bar - 1) / one).Select(g => g.First().Midi % 12);
        Assert.Equal(keys.Select(k => k.TonicPitchClass), tonics);
        Assert.Equal("on", (await host.Store.GetSettingsAsync())["Technique.Through.scales"]);
        Assert.Equal(Music().Score.Expected().Where(n => n.Staff == 1).Select(n => n.Midi), Music().Notes.Select(n => n.Midi));

        // The piece player's loop starts with the current bar, then extends to the selected end.
        await view.Find(".change-done").ClickAsync(new MouseEventArgs());
        await view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.Equal(1, Music().LoopBars));
        await view.InvokeAsync(() => view.FindComponent<Piece>().Instance.Chose(one + 1));
        view.WaitForAssertion(() => Assert.Equal(one + 1, Music().LoopBars));
    }

    [Theory]
    [InlineData("scales", false)]
    [InlineData("scales", true)]
    [InlineData("arpeggios", false)]
    [InlineData("independence", false)]
    public async Task Finishing_a_looped_set_keeps_Play_available_when_switching_hands(string drill, bool fromToday)
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var choice = new TechniqueChoice(new Prima.Core.Music.Key(0), ScaleKind.Major, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync($"technique-choice:{drill}", choice);
        var route = $"drills/{drill}" + (fromToday ? "?from=today" : "");
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(route);
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForElement(".play-start:enabled");
        var player = view.FindComponent<PlayAlong>().Instance;
        var once = player.Music!.Notes.Count;
        var last = player.Music!.Score.Bars[^1].Number;
        await view.Find(".play-loop .play-mode-option").ClickAsync(new MouseEventArgs());
        await view.InvokeAsync(() => view.FindComponent<Piece>().Instance.Chose(last));
        await view.Find(".play-start:enabled").ClickAsync(new MouseEventArgs());
        const int passes = Prima.Core.Practice.TechniqueState.RunsPerSet;
        foreach (var note in player.Music!.Notes.Take(passes * once))
        {
            clock.NowNs += 300_000_000;
            await view.InvokeAsync(() => piano.Play(note.Midi, clock.NowNs));
        }
        await view.InvokeAsync(player.StopAndSaveAsync);
        Assert.Equal(passes, view.FindComponent<PlaySummary>().Instance.Outcome?.TimesThrough);
        Assert.Single(view.FindAll(".play-start:enabled"));

        await view.Find("[data-hand='left']").ClickAsync(new MouseEventArgs());
        Assert.Equal(HandUse.Left, player.Hand);
        var play = Assert.Single(view.FindAll("[data-piano='go']"));
        Assert.Contains("play-start", play.ClassList);
        Assert.False(play.HasAttribute("disabled"));
        Assert.DoesNotContain("mu-btn-off", play.ClassList);
        await play.ClickAsync(new MouseEventArgs());
        Assert.True(player.Running);
        await view.InvokeAsync(player.StopAndSaveAsync);
    }

    [Fact]
    public async Task A_looped_scale_says_how_many_times_it_went_round_and_that_its_evenness_is_the_last_pass()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        // C major, one octave, the right hand, with a tempo: it opens In time, and looping.
        var choice = new TechniqueChoice(new Prima.Core.Music.Key(0), ScaleKind.Major, 1, HandUse.Right, 1);
        await host.Store.SaveTrackAsync("technique-choice:scales", choice);
        await host.Store.SaveTrackAsync($"technique:scales:{choice.Item("scales").Id}:{HandUse.Right}", Prima.Core.Practice.TechniqueState.New with { Tempo = 60 });
        await host.Store.SetSettingAsync(PlayAlong.LoopKeyOf("scales"), "on");
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/scales");
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance.Loop));
        var bar = view.FindComponent<PlayAlong>();
        Assert.Equal(PlayMode.InTime, bar.Instance.Mode);
        Assert.Equal(bar.Instance.Music!.Score.Bars.Count, bar.Instance.Music.LoopBars);
        var once = bar.Instance.Music.Score.Expected().Count(n => n.Staff == 1);

        // Twice round on the beat, and the third time's first note; then Stop.
        await view.InvokeAsync(() => bar.Instance.Start());
        var run = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
        foreach (var note in run.Expected.Take(2 * once + 1))
        {
            clock.NowNs = run.TimeAt(note.Beat);
            piano.Play(note.Midi, clock.NowNs);
            clock.NowNs += 300_000_000;
            piano.Release(note.Midi, clock.NowNs);
        }
        await view.InvokeAsync(bar.Instance.StopAndSaveAsync);

        view.WaitForAssertion(() => Assert.Equal(2, view.FindComponent<PlaySummary>().Instance.Outcome?.Passes.Count));
        await view.Find(".sum-more").ClickAsync(new MouseEventArgs());
        view.WaitForElement("#sum-details");
        var attempt = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "scale"));
        using var measures = System.Text.Json.JsonDocument.Parse(attempt.Measures);
        Assert.True(measures.RootElement.GetProperty("valid").GetBoolean());
        Assert.Equal(once, measures.RootElement.GetProperty("right").GetInt32());
        var technique = measures.RootElement.GetProperty("technique");
        Assert.Equal(JsonValueKind.Object, technique.GetProperty("right").ValueKind);
        Assert.Equal(JsonValueKind.Null, technique.GetProperty("left").ValueKind);
    }

    [Fact]
    public async Task Round_a_loop_a_drills_sets_follow_one_another()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo("drills/geography?option=note-landings");
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "geography"));
        view.WaitForAssertion(() => Assert.NotNull(registry.DrillAnswer));
        await view.WaitForElement(".drill-loop .play-mode-option").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.Equal("true", view.Find(".drill-loop .play-mode-option").GetAttribute("aria-checked")));
        Assert.Equal("on", (await host.Store.GetSettingsAsync())[PlayAlong.LoopKeyOf("drill-geography")]);

        // A set of ten, each played right. The sheet says it's painted only when its music changes, as in the browser.
        var (itemReadout, painted) = (".reading-bar .mu-readout-value", "");
        for (var played = 0; played < 10; played++)
        {
            var sheet = view.FindComponent<Sheet>().Instance;
            if (sheet.Mei != painted) await view.InvokeAsync(() => sheet.OnPainted.InvokeAsync(clock.NowNs));
            painted = sheet.Mei;
            var item = view.Find(itemReadout).TextContent;
            clock.NowNs += 100_000_000;
            piano.Play(registry.DrillAnswer!(true)[0][0], clock.NowNs);
            view.WaitForAssertion(() => Assert.NotEqual(item, view.Find(itemReadout).TextContent), TimeSpan.FromSeconds(5));
        }

        // The set is kept, and the next has begun by itself: no summary to stop at, and how the last one went in the bar.
        Assert.NotNull(registry.DrillAnswer);
        Assert.Empty(view.FindAll("[data-piano='go']"));
        var attempt = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.FromDateTime(DateTime.Now), "geography"));
        using var performance = JsonDocument.Parse(attempt.Measures);
        Assert.Equal(10, performance.RootElement.GetProperty("items").GetInt32());
        Assert.Equal(1d, performance.RootElement.GetProperty("share").GetDouble());
    }
}
