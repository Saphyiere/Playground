using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Prima.UI.Pages;
using Prima.UI.Components;
using Prima.Core.Scoring;
using Prima.UI.Practice;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.UI.Host;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class StandardRoutineTests
{
    [Fact]
    public async Task Adding_playback_opens_the_original_drill_and_can_skip_without_a_piano()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var playback = OwnRoutines.Activity(Exercises.Find("playback")!);
        var routine = await service.MakeAsync("Ear practice", [playback]);
        var day = (await service.DayAsync(routine.Revision))!;
        var url = await service.OpenAsync(day.Id, playback.Recipe.Id);
        Assert.StartsWith("drills/playback?execution=", url, StringComparison.Ordinal);
        Assert.Null(playback.Guide);
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo(url);
        var view = host.Context.Render<PlaybackPractice>();
        var destination = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        nav.LocationChanged += (_, change) => destination.TrySetResult(change.Location);
        await view.WaitForElement("[data-action=routine-skip]").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.Empty(view.FindAll("[role=alert]").Select(p => p.TextContent));
        Assert.Equal(RoutineItemState.Skipped, (await service.GetDayAsync(day.Id))!.Items.Single().State);
        var location = await destination.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.EndsWith($"routines/{routine.Revision}", location, StringComparison.Ordinal);
        Assert.Empty(await service.RunsAsync());
    }

    [Fact]
    public async Task Only_accepted_custom_music_is_listed_and_playing_it_alone_leaves_the_routine_untouched()
    {
        await using var host = new ComponentHost();
        var job = RoutineStoreTests.ReadyJob();
        var original = Assert.Single(job.Prepared!);
        var music = Exercises.Find("octave-jump")!.Music!(new(0), HandUse.Right);
        var mei = MeiWriter.Write(music);
        var source = new RoutineSource("source", "Piece", RoutineCompiler.SourceRevision(mei), mei, true);
        var recipe = original.Recipe with
        {
            Id = "custom", Kind = "generated", TargetId = "jump", Mode = "wait",
            SourceEventIds = RoutineCompiler.SourceEvents(music).Take(2).Select(e => e.Id).ToArray(),
        };
        var request = job.Request with { PieceId = source.PieceId };
        var plan = job.Draft! with { Items = [original.Recipe, recipe] };
        job = job with { Request = request, Source = source, Prepared = RoutineCompiler.Prepare(plan, request, source), Draft = plan };
        var saved = job.Prepared.Single(i => i.Recipe.Id == recipe.Id);
        var score = MeiReader.Read(saved.Mei);
        await host.Store.CreateRoutineJobAsync(job);
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("exercises?show=claude");
        var draft = host.Context.Render<ExerciseList>();
        draft.WaitForElement("nav[aria-busy=false]");
        Assert.Empty(draft.FindAll("[data-custom]"));
        var routine = await host.Store.AcceptRoutineAsync(job.Id);
        var catalogue = host.Context.Render<ExerciseList>();
        catalogue.WaitForElement("[data-custom]");
        var link = Assert.Single(catalogue.FindAll("[data-custom]"));
        Assert.Equal($"exercises/claude/{routine.Revision}/custom", link.GetAttribute("href"));
        var page = host.Context.Render<RoutinePlay>(p => p.Add(r => r.Revision, routine.Revision).Add(r => r.ItemId, recipe.Id));
        page.WaitForAssertion(() => Assert.Equal(saved.Mei, page.FindComponent<Sheet>().Instance.Mei));
        Assert.Empty(page.FindAll("[data-routine-context]"));
        var piece = page.FindComponent<Piece>().Instance;
        Assert.Null(await host.Store.GetPieceAsync(piece.Id));
        await page.InvokeAsync(() => piece.Looped(1, 2));
        Assert.Equal(2, piece.MusicNow!.LoopBars);
        await page.InvokeAsync(piece.ClearSelection);
        Assert.Null(piece.MusicNow.LoopBars);
        var player = page.FindComponent<PlayAlong>().Instance;
        var count = score.Expected().Count;
        var outcome = new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(count, count, count, 0, 10), [], false, 1);
        await page.InvokeAsync(() => player.OnFinished.InvokeAsync(outcome));
        var run = Assert.Single(await host.Store.GetPieceRunsAsync(includeActivities: true));
        Assert.Equal(saved.Mei, await host.Store.GetRunScoreAsync(run.Run.ScoreRevision!));
        Assert.Empty(await host.Store.GetRoutineExecutionsAsync(routine.Revision));
        Assert.Equal(0, host.Claude.Calls);
    }

    [Fact]
    public async Task An_accepted_excerpt_uses_the_selected_bars_and_keeps_one_marked_run_with_its_routine()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var piece = await host.AddPiece(bars: 6);
        var source = await service.PrepareSourceAsync(piece.Id, confirmHands: true);
        var request = new RoutineRequest(5, "Practice", source.PieceId);
        var recipe = new RoutineItem
        {
            Id = "phrase", Kind = "excerpt", TargetId = "source", Title = "Melody", Purpose = "Play in time",
            FirstBar = 3, LastBar = 5, Mode = "wait", Hands = HandUse.Right, Tempo = 68,
        };
        var draft = new RoutineDraft("Phrase", "Practice", [recipe]);
        var job = RoutineStoreTests.ReadyJob() with
        {
            Request = request, Source = source, Draft = draft, Prepared = RoutineCompiler.Prepare(draft, request, source),
        };
        await host.Store.CreateRoutineJobAsync(job);
        var routine = await service.AcceptAsync(job.Id);
        var day = await service.DayAsync(routine.Revision);
        var execution = await service.BeginExecutionAsync(day!.Id, recipe.Id);
        host.Context.Services.GetRequiredService<PrimaSettings>().AfterRun = "review";
        var page = host.Context.Render<RoutinePlay>(p => p.Add(r => r.ExecutionId, execution.Id));
        page.WaitForElement($"[data-routine-context='{execution.Id}']");
        page.WaitForElement($"a[href='library/{piece.Id}?bar=3']");
        var practice = page.FindComponent<Piece>().Instance;
        var player = page.FindComponent<PlayAlong>().Instance;
        Assert.Equal(PlayMode.WaitForMe, player.Ask);
        Assert.Equal(68, player.Tempo);
        Assert.Equal(3, practice.MusicNow!.Score.Bars.Count);
        await page.InvokeAsync(() => practice.Chose(2));
        var note = player.Music!.Notes[0];
        Assert.Equal(2, note.Bar);
        var outcome = new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(1, 2, 0, 1, 2),
            [new PlayedNote(note.Midi + 1, 10, 20, 70), new PlayedNote(note.Midi, 30, 40, 70)], true, 2)
        {
            Marks = [new SheetMark(note.Id, "wrong")],
        };
        await page.InvokeAsync(() => player.OnStarting.InvokeAsync());
        await page.InvokeAsync(() => player.OnFinished.InvokeAsync(outcome));
        var kept = Assert.Single(await host.Store.GetPieceRunsAsync(includeActivities: true)).Run;
        page.WaitForAssertion(() => Assert.Equal(kept.Id, Assert.Single(page.FindComponent<DeepReview>().Instance.Runs).Id));
        Assert.True(kept.Stopped);
        Assert.Equal(2, kept.From);
        Assert.Equal(2, Assert.Single(kept.Trouble).Bar);
        Assert.Equal(execution.Item.Mei, await host.Store.GetRunScoreAsync(kept.ScoreRevision!));
        Assert.Equal(kept.Id, Assert.Single(await host.Store.GetRoutineAttemptIdsAsync(routine.Revision, recipe.Id)));
        var saved = Assert.Single(await host.Store.GetAttemptsAsync(day.Day));
        Assert.Equal(recipe.Id, saved.SetId);
        using var keys = System.Text.Json.JsonDocument.Parse(saved.Played);
        Assert.Equal(2, keys.RootElement.GetArrayLength());
        Assert.Equal(0, (await service.GetExecutionAsync(execution.Id))!.CompletedPasses);
        Assert.Null(await host.Store.GetPieceAsync(practice.Id));
    }

    [Fact]
    public async Task Built_in_filters_select_collections_and_levels_without_modifying_ownership()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("routines?whose=lessons");
        var page = host.Context.Render<RoutineLibrary>();
        page.WaitForElement("#routine-collection").Click();
        page.WaitForElement("[role=menuitemradio][data-value=Technique]").Click();
        page.WaitForElement("#routine-level").Click();
        page.WaitForElement("[role=menuitemradio][data-value=Beginner]").Click();
        var expected = BuiltInRoutines.All.Where(r => r.Collection == "Technique" && r.Stage == "Beginner").Select(r => r.Revision);
        page.WaitForAssertion(() => Assert.Equal(expected, page.FindAll("[data-routine]").Select(r => r.GetAttribute("data-routine"))));
        Assert.Empty(await host.Context.Services.GetRequiredService<RoutineService>().RoutinesAsync());
    }

    [Fact]
    public void A_jump_counts_the_first_sounding_landing_only_after_it_was_reached()
    {
        var notes = ExerciseMusic.ChordJump(new(0), HandUse.Right).Expected();
        var result = new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(6, notes.Count, 5, 1, 3) { StepNs = [10, 20] }, [], true, 2)
        {
            Marks = [.. notes.Take(6).Select(n => new SheetMark(n.Id, "right"))],
        };
        Assert.True(result.FirstLanding("chord-jump", notes));
        Assert.Null(result.FirstLanding("five", notes));
        Assert.Null((result with { Marks = result.Marks.Take(3).ToList() }).FirstLanding("chord-jump", notes));
        Assert.False((result with { Marks = [.. result.Marks.Take(5), new SheetMark(notes[5].Id, "wrong")] }).FirstLanding("chord-jump", notes));
    }

    [Fact]
    public async Task Skill_stage_style_and_collection_filters_select_their_own_material()
    {
        Assert.Equal(Exercises.All.Select(e => e.Id).Order(), ExerciseGuide.Entries.Keys.Order());
        foreach (var exercise in Exercises.All)
        {
            var advice = ExerciseGuide.Entries[exercise.Id];
            Assert.NotEmpty(advice.Skills);
            Assert.All(advice.Skills, topic => Assert.True(ExerciseGuide.Topics.ContainsKey(topic)));
            if (exercise.ToPlay) Assert.InRange(advice.Stage, 1, 8);
        }
        await using var host = new ComponentHost();
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        foreach (var (query, has, excludes) in new[]
        {
            ("by=skills&trains=skill%2Fjumps", "geography", "trill-2-3"),
            ("by=levels&level=8", "hanon-59", "five"),
            ("by=styles&trains=style%2FPop%20and%20rock", "four-chords", "hanon-53"),
            ("by=collections&trains=collection%2FCzerny", "scales", "pedal-alone"),
        })
        {
            nav.NavigateTo($"exercises?{query}");
            var page = host.Context.Render<ExerciseList>();
            page.WaitForElement($"[data-exercise='{has}']");
            Assert.Empty(page.FindAll($"[data-exercise='{excludes}']"));
        }
    }

    [Fact]
    public void Dotted_variations_and_neighbor_fingers_change_the_actual_music()
    {
        var key = new Prima.Core.Music.Key(0);
        var dotted = ExerciseFamilies.Of("long-short")!;
        var before = dotted.Music(key, HandUse.Right, dotted.Usual).Expected();
        var reversed = dotted.Music(key, HandUse.Right, dotted.Read("rhythm=short")).Expected();
        Assert.Equal(before.Select(n => n.Midi), reversed.Select(n => n.Midi));
        Assert.Equal([360, 120], before.Take(2).Select(n => n.Length));
        Assert.Equal([120, 360], reversed.Take(2).Select(n => n.Length));
        var neighbours = ExerciseFamilies.Of("trill-2-3")!;
        var firstPair = neighbours.Music(key, HandUse.Right, neighbours.Read("pair=1"));
        Assert.Equal([60, 62], firstPair.Expected().Take(2).Select(n => n.Midi));
        Assert.Equal(Exercises.Find("trill-1-2")!.Music!(key, HandUse.Right).Expected(), firstPair.Expected());
    }

    [Fact]
    public async Task Hanon_routines_open_the_existing_studies_without_changing_the_book()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var focus = (await service.RoutinesAsync(true)).Single(r => r.StandardKey == "hanon-focus");
        Assert.Equal(["hanon-06", "hanon-05"], focus.Items.Select(i => i.Recipe.TargetId));
        var page = host.Context.Render<RoutineLibrary>();
        page.WaitForElement($"[data-routine='{focus.Revision}']");
        await page.Find("[data-action=hanon-routines]").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        foreach (var route in new[] { "hanon/book", "hanon/keys", focus.Revision })
            page.WaitForElement($"a[href='routines/{route}']");
        var day = (await service.DayAsync(focus.Revision))!;
        var routeToStudy = await service.OpenAsync(day.Id, day.Items[0].ItemId);
        Assert.StartsWith("exercises/hanon-06?execution=", routeToStudy, StringComparison.Ordinal);
        Assert.Null(await host.Store.GetTrackAsync<HanonPlace>("hanon:book"));
        Assert.Null(await host.Store.GetTrackAsync<HanonPlace>("hanon:keys"));
    }

    [Fact]
    public async Task All_built_ins_open_the_catalogue_player_and_leave_yours_empty()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var defaults = await service.RoutinesAsync(true);
        Assert.Equal(StandardRoutines.All.Count + RcmTechnique.Levels.Count, defaults.Count);
        Assert.Empty(await service.RoutinesAsync());
        foreach (var routine in defaults)
        {
            Assert.True(routine.BuiltIn);
            Assert.NotEmpty(routine.Items);
            var day = (await service.DayAsync(routine.Revision))!;
            foreach (var step in routine.Items)
            {
                Assert.Null(step.Guide);
                var exercise = OwnRoutines.ExerciseOf(step.Recipe);
                Assert.NotNull(exercise);
                Assert.True(OwnRoutines.CanHave(exercise));
                var route = await service.OpenAsync(day.Id, step.Recipe.Id);
                Assert.StartsWith((exercise.Route ?? $"exercises/{exercise.Id}") + "?execution=", route, StringComparison.Ordinal);
                var current = new RoutineSession(service);
                Assert.True(await current.LoadAsync(route.Split('=')[1]));
                Assert.Equal(routine.Collection == "RCM", current.Fixed);
                Assert.Equal(routine.Collection == "RCM", current.Rcm is not null);
                if (!current.Fixed)
                {
                    Assert.True(exercise.ToPlay);
                    Assert.NotNull(current.Option);
                    Assert.Equal(step.OptionId, current.Option.Id);
                    Assert.Equal(step.Recipe.TargetId, current.Option.TargetId);
                }
            }
        }
        Assert.Empty(await service.RoutinesAsync());
        Assert.Equal(0, host.Claude.Calls);
    }

    [Fact]
    public void Every_updated_standard_has_an_explicit_variation_and_retains_its_time_budget()
    {
        foreach (var previous in StandardRoutines.Legacy)
        {
            var current = Assert.Single(BuiltInRoutines.All, r => r.StandardKey == previous.Key);
            Assert.Equal(previous.Minutes, current.Items.Sum(i => i.Recipe.Minutes));
            Assert.Equal(current.Items.Count, current.Items.Select(i => i.OptionId).Distinct().Count());
            foreach (var prepared in current.Items)
            {
                var choice = Assert.IsType<ExerciseOption>(OwnRoutines.OptionOf(prepared));
                Assert.Contains(ExerciseCatalogue.Playable, e => e.Id == ExerciseCatalogue.Parent(choice.Id));
                Assert.Equal(choice.TargetId, prepared.Recipe.TargetId);
                Assert.Equal(Math.Max(1, choice.Step), prepared.Recipe.Step);
            }
        }
    }

    [Fact]
    public async Task Opposite_rhythms_in_a_copy_play_their_own_notes_after_reopening_and_retain_standalone_choices()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var source = (await service.RoutinesAsync(true)).Single(r => r.StandardKey == "even-scales");
        var copy = await service.CopyAsync(source.Revision);
        var day = (await service.DayAsync(copy.Revision))!;
        var kept = new ExerciseChoice(0, false, HandUse.Right, 58) { Variation = "rhythm=short" };
        await host.Store.SaveTrackAsync("exercise:long-short", kept);
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        foreach (var (id, durations) in new[] { ("long-short", new[] { 360, 120 }), ("short-long", new[] { 120, 360 }) })
        {
            var step = Assert.Single(copy.Items, i => i.OptionId == id);
            nav.NavigateTo(await service.OpenAsync(day.Id, step.Recipe.Id));
            var page = host.Context.Render<ExercisePractice>(p => p.Add(r => r.Id, step.Recipe.TargetId));
            page.WaitForAssertion(() => Assert.Equal(durations, page.FindComponent<PlayAlong>().Instance.Music!.Notes.Take(2).Select(n => n.Length)));
            await page.InvokeAsync(() => page.FindComponent<PlayAlong>().Instance.TempoChanged.InvokeAsync(63));
            Assert.Equal(kept, await host.Store.GetTrackAsync<ExerciseChoice>("exercise:long-short"));
            await host.Context.DisposeComponentsAsync();
        }
    }

    [Fact]
    public async Task Personal_and_AI_choices_of_the_same_player_survive_save_and_copy()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var options = ExerciseCatalogue.Playable.SelectMany(e => ExerciseCatalogue.Options(e.Id)).ToArray();
        var mine = await service.MakeAsync("All", [.. options.Select(o => OwnRoutines.Activity(o, 1))]);
        var saved = await service.GetDefinitionAsync(mine.Revision);
        Assert.Equal(options.Select(o => o.Id), saved!.Items.Select(i => OwnRoutines.OptionOf(i)?.Id));
        Assert.Equal(options.Length, saved.Items.Select(i => i.Recipe.Id).Distinct().Count());

        var job = RoutineStoreTests.ReadyJob();
        var plan = new RoutineDraft("Choices", "Mixed", [
            new() { Id = "a", Kind = "exercise", TargetId = "trill-1-2", Title = "Pair", Purpose = "Alternate", Tempo = 46, Fifths = 1 },
            new() { Id = "b", Kind = "drill", TargetId = "independence", Title = "Pair", Purpose = "Play evenly", Step = 3 },
            new() { Id = "c", Kind = "drill", TargetId = "chord-changes", Title = "Shapes", Purpose = "Change chords", Mode = "time" },
        ]);
        await host.Store.CreateRoutineJobAsync(job with { Draft = plan, Prepared = RoutineCompiler.Prepare(plan, job.Request) });
        var accepted = await service.AcceptAsync(job.Id);
        foreach (var routine in new[] { accepted, await service.CopyAsync(accepted.Revision) })
        {
            var day = (await service.DayAsync(routine.Revision))!;
            var players = new List<RoutineSession>();
            foreach (var step in routine.Items)
            {
                var route = await service.OpenAsync(day.Id, step.Recipe.Id);
                var current = new RoutineSession(service);
                Assert.True(await current.LoadAsync(route.Split('=')[1], step.Recipe.Kind, step.Recipe.TargetId));
                Assert.True(current.Fixed);
                players.Add(current);
            }
            Assert.Equal(("trill-2-3", "pair=1", 46d, 1), (players[0].Item!.TargetId, players[0].Option!.Variation, players[0].Item!.Tempo, players[0].Item!.Fifths));
            Assert.Equal(("independence-3", 3), (players[1].Option!.Id, players[1].Option!.Step));
            Assert.Equal(("chords", "music"), (players[2].Item!.TargetId, players[2].Option!.DrillMode));
        }
    }

    [Fact]
    public async Task Saved_legacy_lessons_still_resolve_their_original_material()
    {
        static string Library([CallerFilePath] string path = "") => Path.GetFullPath("../../library", Path.GetDirectoryName(path)!);
        await using var host = new ComponentHost(bundle: new FolderBundle(Library()));
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        await service.RoutinesAsync();
        await host.Store.InstallLessonsAsync(Lessons.All);
        var lessons = (await service.RoutinesAsync(true)).Where(r => r.BuiltIn).ToList();
        Assert.Equal(Lessons.All.Count, lessons.Count);
        Assert.Equal(lessons.Count, lessons.Select(l => l.StandardKey).Distinct().Count());
        Assert.Equal([8, 12, 18, 22, 28, 32, 40], lessons.Where(l => l.Collection == "Daily").Select(l => l.Request.Minutes));
        foreach (var lesson in lessons)
        {
            Assert.False(lesson.Own);
            var day = (await service.DayAsync(lesson.Revision))!;
            Assert.Equal(lesson.Items.Count, day.Items.Count);
            foreach (var item in lesson.Items)
            {
                var run = await service.BeginExecutionAsync(day.Id, item.Recipe.Id);
                Assert.NotNull(run.Item.Guide);
                Assert.Equivalent(item.Recipe, run.Item.Recipe, strict: true);
                Assert.InRange(item.Recipe.Minutes, 1, 30);
                if (item.Recipe.Mode == "self")
                {
                    Assert.Empty(run.Item.Mei);
                    continue;
                }
                Assert.True(run.Item.Mei.Length > 0, item.Recipe.Id);
                var score = MeiReader.Read(run.Item.Mei);
                Assert.NotEmpty(score.Expected());
                Assert.All(score.Expected(), n => Assert.InRange(n.Midi, 21, 108));
                if (item.Recipe.FirstBar is int first) Assert.Equal(item.Recipe.LastBar - first + 1, score.Bars.Count);
                if (item.Recipe.Kind is "study" or "piece" && item.Recipe.Hands != HandUse.Together)
                    Assert.All(score.Expected(), n => Assert.Equal(item.Recipe.Hands == HandUse.Right ? 1 : 2, n.Staff));
            }
        }
    }

    [Fact]
    public async Task Old_edits_deletions_stars_and_open_sessions_survive_install_and_reinstall()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        await service.RoutinesAsync();
        var old = new List<RoutineDefinition>();
        foreach (var original in StandardRoutines.Legacy.Take(3))
        {
            var saved = await service.MakeAsync(original.Title,
                [.. original.Activities.Select(a => OwnRoutines.Activity(Exercises.Find(a.Id)!, a.Minutes))], original.Purpose);
            old.Add(await service.SaveAsync(saved with { StandardKey = original.Key }));
        }
        await service.SaveAsync(old[1] with { Title = "Personal" });
        await service.StarAsync(old[0].Revision, true);
        await service.FollowAsync(old[0].Revision);
        var day = (await service.DayAsync(old[2].Revision))!;
        var first = await service.BeginExecutionAsync(day.Id, old[2].Items[0].Recipe.Id);
        await service.CheckpointAsync(first.Id, 17, true);
        await RoutineService.PutInStandardAsync(host.Store);
        await RoutineService.PutInStandardAsync(host.Store);
        var listed = await service.RoutinesAsync(true);
        var updated = Assert.Single(listed, r => r.StandardKey == old[0].StandardKey);
        Assert.True(updated.BuiltIn);
        Assert.Equal(updated.Revision, (await service.ActiveAsync())!.Revision);
        Assert.Contains(updated.Revision, await service.StarredAsync());
        Assert.Contains(listed, r => r.Revision == old[1].Revision && r.Title == "Personal" && r.Own && r.StandardKey == null);
        Assert.DoesNotContain(listed, r => r.StandardKey == "quick-warm-up");
        Assert.Equal(17, (await service.GetExecutionAsync(first.Id))!.ActiveSeconds);
        Assert.Equal(old[2].Revision, (await service.GetDayAsync(day.Id))!.Revision);
        Assert.Contains(listed, r => r.Revision == old[2].Revision);
        Assert.True((await service.GetDefinitionAsync(old[0].Revision))!.Superseded);
    }

    [Fact]
    public async Task Copies_of_legacy_lessons_keep_their_configuration_and_leave_independent_settings_alone()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        await service.RoutinesAsync();
        await host.Store.InstallLessonsAsync(Lessons.All);
        var lesson = (await service.RoutinesAsync(true)).Single(r => r.StandardKey == "hanon-focus");
        var copy = await service.CopyAsync(lesson.Revision);
        Assert.True(copy.Own);
        var day = (await service.DayAsync(copy.Revision))!;
        var item = copy.Items[1].Recipe;
        var execution = await service.BeginExecutionAsync(day.Id, item.Id);
        Assert.Equal(("wait", HandUse.Right, 1, 1), (item.Mode, item.Hands, item.FirstBar, item.LastBar));
        var score = MeiReader.Read(execution.Item.Mei);
        Assert.Single(score.Bars);
        Assert.Equal([48, 57, 55, 57, 53, 57, 52, 57], score.Expected().Select(n => n.Midi));
        var session = new Prima.UI.Practice.RoutineSession(service);
        Assert.True(await session.LoadAsync(execution.Id));
        Assert.True(session.Fixed);
        Assert.Null(await host.Store.GetTrackAsync<object>("exercise:hanon-06"));
        await service.SaveAsync(copy with { Items = copy.Items.Skip(1).ToList() });
        Assert.Equal(lesson.Items.Count, (await service.GetDefinitionAsync(lesson.Revision))!.Items.Count);
    }
}
