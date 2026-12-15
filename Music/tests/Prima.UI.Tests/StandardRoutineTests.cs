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
            ("by=skills&trains=skill%2Fjumps", "octave-jump", "trill-2-3"),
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
    public async Task The_musical_objective_is_explicit_and_independent_of_book_progress()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var lesson = (await service.RoutinesAsync(true)).Single(r => r.StandardKey == "hanon-focus");
        var page = host.Context.Render<Routine>(p => p.Add(r => r.Revision, lesson.Revision));
        page.WaitForElement("[data-action=lesson-objective]");
        await page.InvokeAsync(() => page.Find("[data-action=lesson-objective]").Click());
        Assert.True(await host.Store.GetTrackAsync<bool>($"lesson-goal:{lesson.Revision}"));
        Assert.Null(await host.Store.GetTrackAsync<HanonPlace>("hanon:book"));
        Assert.All((await service.DayAsync(lesson.Revision))!.Items, i => Assert.Equal(RoutineItemState.NotStarted, i.State));
    }

    [Fact]
    public async Task Every_lesson_opens_playable_material_or_an_explicit_self_check()
    {
        static string Library([CallerFilePath] string path = "") => Path.GetFullPath("../../library", Path.GetDirectoryName(path)!);
        await using var host = new ComponentHost(bundle: new FolderBundle(Library()));
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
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
        foreach (var original in StandardRoutines.All.Take(3))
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
    public async Task Copies_keep_the_guided_configuration_and_leave_independent_settings_alone()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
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
