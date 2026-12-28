using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;
using Prima.UI.Storage;

namespace Prima.UI.Tests;

public class RcmTechniqueRoutineTests
{
    [Fact]
    public async Task RcmTechniqueReopensTheBuiltInLevelWithoutCreatingAPersonalCopy()
    {
        await using var host = new ComponentHost();
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        await service.RecentAsync();
        var view = host.Context.Render<RoutineLibrary>();
        await view.WaitForElement("[data-action='rcm-routine']").ClickAsync(new MouseEventArgs());
        Assert.Equal(RcmTechnique.Levels.Select(l => $"rcm-{l.Key}"), view.FindAll(".rcm-levels [data-action^='rcm-']").Select(b => b.GetAttribute("data-action")));
        await view.WaitForElement("[data-action='rcm-1']:enabled").ClickAsync(new MouseEventArgs());

        var made = (await service.RoutinesAsync(true)).Single(r => r.Items.Any(i => i.Recipe.Id == "rcm-1-scales"));
        Assert.True(made.BuiltIn);
        Assert.Empty(await service.RoutinesAsync());
        Assert.Equal(["rcm-1-scales", "rcm-1-contrary", "rcm-1-chromatic", "rcm-1-broken", "rcm-1-solid"], made.Items.Select(i => i.Recipe.Id));
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        Assert.EndsWith($"routines/{made.Revision}", nav.Uri, StringComparison.Ordinal);

        nav.NavigateTo("routines");
        var again = host.Context.Render<RoutineLibrary>();
        again.WaitForElement($"[data-routine='{made.Revision}']");
        await again.InvokeAsync(() => again.Find("[data-action='rcm-routine']").ClickAsync(new MouseEventArgs()));
        await again.InvokeAsync(() => again.Find("[data-action='rcm-1']").ClickAsync(new MouseEventArgs()));

        Assert.Single(await service.RoutinesAsync(true), r => r.Items.Any(i => i.Recipe.Id == "rcm-1-scales"));
        Assert.Empty(await service.RoutinesAsync());
        Assert.EndsWith($"routines/{made.Revision}", nav.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ItsScaleOpensAtTheSelectedKeyFormAndHandWithAnUntimedFirstPass()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var level = RcmTechnique.Level("1")!;
        var routine = await service.MakeAsync(level.Title, level.Items, level.Summary);
        var day = await service.DayAsync(routine.Revision);
        var today = RcmTechnique.Find("rcm-1-scales")!.At(9);
        await host.Store.SaveTrackAsync(RcmPractice.Track(routine.Revision, today.Activity.Id), new RcmPractice(today.Index));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(await service.OpenAsync(day!.Id, "rcm-1-scales"));

        var view = host.Context.Render<TechniquePractice>();

        view.WaitForAssertion(() => Assert.Equal(today.Key, view.FindComponent<PlayAlong>().Instance.Music?.Score.Key));
        var player = view.FindComponent<PlayAlong>().Instance;
        Assert.Equal(today.Activity.Tempo, player.Tempo);
        Assert.Equal(today.Key, player.Music!.Score.Key);
        Assert.All(player.Music.Notes, note => Assert.Equal(today.Hands == HandUse.Left ? 2 : 1, note.Staff));
        Assert.Equal(29, player.Music.Notes.Count);
        Assert.Equal(Prima.Core.Music.Ticks.Eighth, player.Music.Score.Bars[0].Voices.SelectMany(v => v.Events).OfType<Prima.Core.Music.Notes>().First().Length);
        Assert.Equal(PlayMode.WaitForMe, player.Ask);
    }

    [Fact]
    public async Task ItsExerciseUsesRealTripletsAtALearningTempo()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var level = RcmTechnique.Level("1")!;
        var routine = await service.MakeAsync(level.Title, level.Items, level.Summary);
        var day = await service.DayAsync(routine.Revision);
        var today = RcmTechnique.Find("rcm-1-broken")!.At(0);
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(await service.OpenAsync(day!.Id, "rcm-1-broken"));

        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "broken-inversions"));

        view.WaitForAssertion(() => Assert.Equal(today.Activity.Tempo, view.FindComponent<PlayAlong>().Instance.Tempo));
        var music = view.FindComponent<PlayAlong>().Instance.Music!;
        Assert.Equal(today.Key, music.Score.Key);
        Assert.Equal(24, music.Notes.Count);
        Assert.All(music.Notes, n => Assert.Equal((1, Ticks.Quarter / 3), (n.Staff, n.Length)));
        // It leaves the exercise as you last left it elsewhere.
        Assert.Null(await host.Store.GetTrackAsync<ExerciseChoice>("exercise:broken-inversions"));
    }

    [Fact]
    public async Task ACompletedScaleMovesOneTurnAndRepeatAndManualSelectionReopenThatHand()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var level = RcmTechnique.Level("1")!;
        var routine = await service.MakeAsync(level.Title, level.Items, level.Summary);
        var day = await service.DayAsync(routine.Revision);
        const string id = "rcm-1-scales";
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo(await service.OpenAsync(day!.Id, id));
        var view = host.Context.Render<TechniquePractice>();
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var player = view.FindComponent<PlayAlong>().Instance;
        var count = player.Music!.Notes.Count;
        var wait = new WaitResult(count, count, count, 0, 20);
        await view.InvokeAsync(() => player.OnStarting.InvokeAsync());
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(new(PlayMode.WaitForMe, null, wait with { Notes = 1 }, [], true, 1)));
        Assert.Equal(new RcmPractice(), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
        await view.InvokeAsync(() => player.HandChanged.InvokeAsync(HandUse.Left));
        await view.InvokeAsync(() => player.OnStarting.InvokeAsync());
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(new(PlayMode.WaitForMe, null, wait, [], false, 4)));
        Assert.Equal(new RcmPractice(), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
        await view.InvokeAsync(() => view.Find("[data-action=rcm-restore]").ClickAsync(new MouseEventArgs()));
        Assert.All(player.Music!.Notes, n => Assert.Equal(1, n.Staff));
        await view.InvokeAsync(() => player.OnStarting.InvokeAsync());
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(new(PlayMode.WaitForMe, null, wait, [], false, 4)));
        Assert.Equal(new RcmPractice(1, 0), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
        Assert.Equal(new RcmPractice(), await RcmPractice.ReadAsync(host.Store, routine.Revision, "rcm-1-broken"));
        var history = await host.Store.GetPieceRunsAsync("drill-scales");
        Assert.Equal(["right", "left", "right"], history.Select(h => h.Run.Hands));
        Assert.Equal(history.Select(h => h.Run.Id).Order(), (await host.Store.GetRoutineAttemptIdsAsync(routine.Revision, id)).Order());

        var page = host.Context.Render<Routine>(p => p.Add(c => c.Revision, routine.Revision));
        const string selector = "[data-routine-item='rcm-1-scales'] ";
        page.WaitForElement(selector + "[data-action=rcm-repeat]");
        await page.InvokeAsync(() => page.Find(selector + "[data-action=rcm-repeat]").ClickAsync(new MouseEventArgs()));
        Assert.Equal(new RcmPractice(0, 0), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
        await page.InvokeAsync(() => page.Find(selector + "[data-action=rcm-choose]").ClickAsync(new MouseEventArgs()));
        page.Find(selector + "[data-action=rcm-select]").Click();
        Assert.Equal(18, page.FindAll(selector + "[role=menuitemradio]").Count);
        await page.Find(selector + "[data-value='17']").ClickAsync(new MouseEventArgs());
        var later = await service.DayAsync(routine.Revision, day.Day.AddDays(14));
        var next = new RoutineSession(service);
        await next.LoadAsync((await service.BeginExecutionAsync(later!.Id, id)).Id);
        Assert.Equal(RcmTechnique.Find(id)!.At(17), next.Rcm);
        await next.CompleteAsync(skipped: true);
        Assert.Equal(new RcmPractice(17, 0), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
    }

    [Fact]
    public async Task ExerciseRotationIgnoresPartialLoopsAndKeepsRepeatedPassesOnTheSameTurn()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var level = RcmTechnique.Level("prep-a")!;
        var routine = await service.MakeAsync(level.Title, level.Items, level.Summary);
        var day = await service.DayAsync(routine.Revision);
        const string id = "rcm-prep-a-broken";
        await host.Store.SaveTrackAsync(RcmPractice.Track(routine.Revision, id), new RcmPractice(1));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(await service.OpenAsync(day!.Id, id));
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "triad-walk"));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        var practice = view.FindComponent<Piece>().Instance;
        Assert.Equal(HandUse.Left, practice.HandsNow);
        var notes = practice.MusicNow!.Notes;
        var wait = new WaitResult(notes.Count, notes.Count, notes.Count, 0, 20);
        var run = new PlayOutcome(PlayMode.WaitForMe, null, wait, [.. notes.Select(n => new PlayedNote(n.Midi, n.Tick, n.Tick + n.Length, 60))], false, 2);
        await view.InvokeAsync(() => practice.OnRunStarting.InvokeAsync());
        await view.InvokeAsync(() => practice.KeepRun!(run with { Loop = (1, 1), Passes = [new(1, 1, null)] }));
        Assert.Equal(new RcmPractice(1), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
        for (var i = 0; i < 2; i++)
        {
            await view.InvokeAsync(() => practice.OnRunStarting.InvokeAsync());
            await view.InvokeAsync(() => practice.KeepRun!(run));
            Assert.Equal(new RcmPractice(0, 1), await RcmPractice.ReadAsync(host.Store, routine.Revision, id));
        }
    }

    [Fact]
    public async Task OnlyIntactLegacyCopiesGainNewActivitiesWhileRetainingPracticeDays()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var level = RcmTechnique.Level("2")!;
        var original = level.Items.Where(i => i.Recipe.Id != "rcm-2-formula").ToArray();
        var summary = $"What RCM's 2022 piano syllabus asks of {level.Name}'s technique (page {level.Page}), a key a day";
        var intact = await service.MakeAsync(level.Title, original, summary);
        var edited = await service.MakeAsync(level.Title, [.. original.SkipLast(1)], summary);
        var day = await service.DayAsync(intact.Revision);
        var run = await service.BeginExecutionAsync(day!.Id, original[0].Recipe.Id);
        await service.CheckpointAsync(run.Id, 30, true);
        await RcmPractice.UpgradeAsync(host.Store);
        await RcmPractice.UpgradeAsync(host.Store);
        var updated = await service.GetDefinitionAsync(intact.Revision);
        Assert.Equal(level.Items.Select(i => i.Recipe.Id), updated!.Items.Select(i => i.Recipe.Id));
        Assert.Equal(updated.Items.Sum(i => i.Recipe.Minutes), updated.Request.Minutes);
        var preserved = await service.GetDayAsync(day.Id);
        Assert.Equal(30, preserved!.Items[0].ActiveSeconds);
        Assert.Equal(level.Items.Count, preserved.Items.Count);
        Assert.Equal(edited.Items.Select(i => i.Recipe.Id), (await service.GetDefinitionAsync(edited.Revision))!.Items.Select(i => i.Recipe.Id));
    }
}
