using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class ConsolidatedExercisesTests
{
    [Fact]
    public async Task EveryPlayableIdentityIsReachableAndEachFamilyAppearsOnce()
    {
        await using var host = new ComponentHost();
        var navigation = host.Context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("exercises?show=all");
        var view = host.Context.Render<ExerciseList>();
        view.WaitForElement(".lib-list[aria-busy=false]");
        var ids = view.FindAll(".ex-card").Select(card => card.GetAttribute("data-exercise")!).ToArray();
        Assert.Equal(31, ids.Length);
        Assert.Equal(31, ids.Distinct().Count());
        Assert.All(ids, id => Assert.Equal(id, ExerciseCatalogue.Parent(id)));
        var options = ExerciseCatalogue.Playable.Concat(ExerciseCatalogue.Reference).SelectMany(e => ExerciseCatalogue.Options(e.Id)).ToList();
        Assert.Equal(options.Count, options.DistinctBy(o => o.Id).Count());
        Assert.All(Exercises.All.Where(e => e.ToPlay), e => Assert.Contains(options, o => o.Id == e.Id || o.TargetId == e.Id));
        Assert.All(options, o => Assert.Equal(o.TargetId, o.Entry.Id));
        Assert.Equal(60, ExerciseCatalogue.Playable.Count(e => e.HanonNumber is not null));
        Assert.DoesNotContain(ids, id => id.StartsWith("hanon", StringComparison.Ordinal));
        await view.Find(".head-search").InputAsync(new ChangeEventArgs { Value = Exercises.Find("broken-inversions")!.Name });
        view.WaitForElement("[data-exercise=inversions]");
        Assert.Empty(view.FindAll("[data-exercise=broken-inversions]"));
    }

    [Fact]
    public async Task ChangingFamilyOpensTheExactVariantAndReversesDottedMusic()
    {
        await using var host = new ComponentHost();
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("exercises/five");
        var first = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        first.WaitForElement(".choice-change");
        await Choosing.OpenChange(first);
        await first.WaitForElement("[data-option=short-long]").ClickAsync(new MouseEventArgs());
        Assert.EndsWith("/exercises/long-short?option=short-long", nav.Uri);
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "long-short"));
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance.Music!.Notes[0].Length < view.FindComponent<PlayAlong>().Instance.Music!.Notes[1].Length));
        await Choosing.OpenChange(view);
        await view.WaitForElement("[data-option=long-short]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.True(view.FindComponent<PlayAlong>().Instance.Music!.Notes[0].Length > view.FindComponent<PlayAlong>().Instance.Music!.Notes[1].Length));
    }

    [Fact]
    public async Task EndlessVariationKeepsOneAttemptWhenAdvancingToAnotherReadingMode()
    {
        var piano = new TestPiano(true);
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var speed = OwnRoutines.Activity(ExerciseCatalogue.Option("endless")!);
        var spaced = OwnRoutines.Activity(ExerciseCatalogue.Option("notes")!);
        var routine = await service.MakeAsync("Reading", [speed, spaced]);
        var day = (await service.DayAsync(routine.Revision))!;
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo(await service.OpenAsync(day.Id, speed.Recipe.Id));
        var page = host.Context.Render<EndlessNotes>();
        page.WaitForElement("[data-routine-context]");
        await page.Find(".mu-play").ClickAsync(new MouseEventArgs());
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        await page.InvokeAsync(() => page.FindComponent<Sheet>().Instance.OnPainted.InvokeAsync(clock.NowNs));
        await page.InvokeAsync(() => piano.Play(registry.DrillAnswer!(true)[0][0], clock.NowNs += 250_000_000));
        await page.WaitForElement("[data-action=routine-next]").ClickAsync(new MouseEventArgs());
        for (var i = 0; i < 50 && !nav.Uri.Contains("drills/notes?execution="); i++)
            await Task.Delay(100, Xunit.TestContext.Current.CancellationToken);
        Assert.Contains("drills/notes?execution=", nav.Uri);
        var attempt = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "endless"));
        Assert.Equal([attempt.Id], await host.Store.GetRoutineAttemptIdsAsync(routine.Revision, speed.Recipe.Id));
        Assert.Empty(await host.Store.GetRoutineAttemptIdsAsync(routine.Revision, spaced.Recipe.Id));
    }

    [Theory]
    [InlineData("cadence", 15, HandUse.Left)]
    [InlineData("cadence-far", 15, HandUse.Left)]
    [InlineData("four-chords", 27, HandUse.Left)]
    [InlineData("mirror", 18, HandUse.Together)]
    [InlineData("contrary", 30, HandUse.Together)]
    public async Task NamedRoutineKeepsItsVoicingOrCoordinationAfterSeparatePartRehearsal(string id, int count, HandUse expected)
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var part = new ExerciseChoice(0, false, HandUse.Left, 60) { BassOnly = true };
        await host.Store.SaveTrackAsync($"exercise:{id}", part);
        var step = OwnRoutines.Activity(ExerciseCatalogue.Option(id)!);
        var routine = await service.MakeAsync("Part check", [step]);
        var day = (await service.DayAsync(routine.Revision))!;
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo(await service.OpenAsync(day.Id, step.Recipe.Id));
        var page = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        page.WaitForAssertion(() => Assert.Equal(count, page.FindComponent<PlayAlong>().Instance.Music!.Notes.Count));
        var player = page.FindComponent<PlayAlong>().Instance;
        Assert.Equal(expected, page.FindComponent<Piece>().Instance.HandsNow);
        await page.InvokeAsync(() => player.TempoChanged.InvokeAsync(65));
        Assert.Equal(part, await host.Store.GetTrackAsync<ExerciseChoice>($"exercise:{id}"));
    }

    [Fact]
    public void AliasedTrillIsMusicallyIdenticalInEveryKey()
    {
        var option = ExerciseCatalogue.Option("trill-1-2")!;
        var family = ExerciseFamilies.Of(option.TargetId)!;
        var old = Exercises.Find("trill-1-2")!;
        foreach (var key in Exercises.KeysOf(old))
        {
            foreach (var hands in old.Hands)
            {
                var score = family.Music(key, hands, family.Read(option.Variation));
                Assert.Equal(MeiWriter.Write(old.Music!(key, hands)), MeiWriter.Write(score));
            }
        }
    }
}
