using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Routines;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class RoutineOriginTests
{
    // The original twelve shipped before StandardKey existed. Their tracking list was stored separately.
    private static RoutineDefinition Legacy(StandardRoutine original) => RoutineStoreTests.Own(original.Title) with
    {
        Summary = original.Purpose,
        Items = [.. original.Activities.Select(a => OwnRoutines.Activity(Exercises.Find(a.Id)!, a.Minutes))],
    };

    [Fact]
    public async Task UnkeyedDefaultsReturnToBuiltInWithoutRecreatingADeletedDefault()
    {
        await using var host = new ComponentHost();
        var previous = StandardRoutines.Legacy.Where(s => s.Key != "hanon-focus").ToList();
        await host.Store.SaveTrackAsync(RoutineService.StandardTrack, previous.Select(r => r.Key).ToList());
        var deleted = previous.Single(s => s.Key == "quick-warm-up");
        foreach (var original in previous.Where(s => s != deleted))
            await host.Store.SaveOwnRoutineAsync(Legacy(original));
        var first = (await host.Store.GetRoutineDefinitionsAsync()).First();
        await host.Store.FollowRoutineAsync(first.Revision);
        await host.Store.SaveTrackAsync("routine-stars", new[] { first.Revision });

        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var listed = await service.RoutinesAsync(true);
        Assert.DoesNotContain(listed, r => r.Own);
        Assert.DoesNotContain(listed, r => r.StandardKey == deleted.Key);
        foreach (var original in StandardRoutines.Legacy.Where(s => s != deleted))
            Assert.True(Assert.Single(listed, r => r.StandardKey == original.Key).BuiltIn);
        var replacement = Assert.Single(listed, r => r.StandardKey == previous.Single(s => s.Title == first.Title).Key);
        Assert.Equal(replacement.Revision, (await service.ActiveAsync())!.Revision);
        Assert.Equal([replacement.Revision], await service.StarredAsync());
        await RoutineService.PutInStandardAsync(host.Store);
        Assert.Equal(listed.Select(r => r.Revision), (await service.RoutinesAsync(true)).Select(r => r.Revision));
    }

    [Fact]
    public async Task EditingAnUnkeyedDefaultOrChoosingTheSameNameKeepsPersonalOwnership()
    {
        await using var host = new ComponentHost();
        var original = StandardRoutines.Legacy[0];
        await host.Store.SaveTrackAsync(RoutineService.StandardTrack, new[] { original.Key });
        var renamed = Legacy(original) with { Title = "My edits" };
        var timed = Legacy(original);
        var first = timed.Items[0];
        timed = timed with { Items = [first with { Recipe = first.Recipe with { Minutes = 6 } }, .. timed.Items.Skip(1)] };
        var personal = Legacy(original) with { Summary = "" };
        foreach (var own in new[] { renamed, timed, personal }) await host.Store.SaveOwnRoutineAsync(own);
        var job = RoutineStoreTests.ReadyJob();
        await host.Store.CreateRoutineJobAsync(job);
        var accepted = await host.Store.AcceptRoutineAsync(job.Id);

        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var listed = await service.RoutinesAsync(true);
        Assert.Equal(new[] { renamed.Revision, timed.Revision, personal.Revision }.Order(), listed.Where(r => r.Own).Select(r => r.Revision).Order());
        Assert.Equal(accepted.Revision, Assert.Single(listed, r => !r.Own && !r.BuiltIn).Revision);
        Assert.Equal(accepted.Revision, (await service.ActiveAsync())!.Revision);
    }

    [Fact]
    public async Task AllSixRcmTemplatesKeepTheirRotationAndEditedCopiesStayPersonal()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var cursor = new RcmPractice(2, 1);
        foreach (var level in RcmTechnique.Levels)
        {
            var source = RoutineStoreTests.Own(level.Title) with { Summary = level.Summary, Items = level.Items };
            await host.Store.SaveOwnRoutineAsync(source);
            await host.Store.SaveTrackAsync(RcmPractice.Track(source.Revision, level.Items[0].Recipe.Id), cursor);
        }
        var example = RcmTechnique.Levels[0];
        var edited = RoutineStoreTests.Own(example.Title) with { Summary = example.Summary, Items = [.. example.Items.Skip(1)] };
        await host.Store.SaveOwnRoutineAsync(edited);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var listed = await service.RoutinesAsync(true);
        Assert.Equal(edited.Revision, Assert.Single(listed, r => r.Own).Revision);
        foreach (var level in RcmTechnique.Levels)
        {
            var replacement = Assert.Single(listed, r => r.StandardKey == $"rcm-{level.Key}");
            Assert.True(replacement.BuiltIn);
            var id = level.Items[0].Recipe.Id;
            Assert.Equal(cursor, await RcmPractice.ReadAsync(host.Store, replacement.Revision, id));
            await host.Store.SaveTrackAsync(RcmPractice.Track(replacement.Revision, id), new RcmPractice(1, 0));
        }
        await RoutineService.PutInStandardAsync(host.Store);
        foreach (var level in RcmTechnique.Levels)
        {
            var kept = listed.Single(r => r.StandardKey == $"rcm-{level.Key}");
            Assert.Equal(new RcmPractice(1, 0), await RcmPractice.ReadAsync(host.Store, kept.Revision, level.Items[0].Recipe.Id));
        }
    }

    [Fact]
    public async Task ExplicitCopiesOfFactoryRoutinesRemainEditableWhenUnchanged()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var initial = await service.RoutinesAsync(true);
        Assert.DoesNotContain(initial, r => r.Own);
        var copies = new List<RoutineDefinition>();
        foreach (var key in new[] { "hanon-focus", "rcm-2" })
            copies.Add(await service.CopyAsync(initial.Single(r => r.StandardKey == key).Revision));
        await RoutineService.PutInStandardAsync(host.Store);
        var mine = (await service.RoutinesAsync(true)).Where(r => r.Own).ToList();
        Assert.Equal(copies.Select(r => r.Revision).Order(), mine.Select(r => r.Revision).Order());
        await service.SaveAsync(mine[0] with { Title = "Practice" });
    }

    [Fact]
    public async Task FormerGuidedEditionsKeepTheirOpenSessionsAndLeaveTheCurrentList()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var retired = Lessons.All.Single(l => l.StandardKey == "beginner-minuet");
        var replaced = Lessons.All.Single(l => l.StandardKey == "hanon-focus");
        await host.Store.InstallLessonsAsync(Lessons.All);
        await host.Store.SaveTrackAsync("routine-stars", new[] { retired.Revision, replaced.Revision });
        await host.Store.FollowRoutineAsync(retired.Revision);
        var day = (await host.Store.GetOrCreateRoutineDayAsync(DateOnly.FromDateTime(DateTime.Now), replaced.Revision))!;
        var run = await host.Store.BeginRoutineExecutionAsync(day.Id, day.Items[0].ItemId);
        await host.Store.CheckpointRoutineExecutionAsync(run.Id, 25, true);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var listed = await service.RoutinesAsync(true);
        Assert.Equal(BuiltInRoutines.All.Select(r => r.Revision).Order(), listed.Select(r => r.Revision).Order());
        Assert.True((await service.GetDefinitionAsync(retired.Revision))!.Superseded);
        Assert.Null(await service.ActiveAsync());
        var current = Assert.Single(listed, r => r.StandardKey == replaced.StandardKey);
        Assert.Equal([current.Revision], await service.StarredAsync());
        Assert.Equal(replaced.Revision, (await service.GetDayAsync(day.Id))!.Revision);
        Assert.Equal(25, (await service.GetExecutionAsync(run.Id))!.ActiveSeconds);
    }
}
