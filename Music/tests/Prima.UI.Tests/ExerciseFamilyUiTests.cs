using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

public class ExerciseFamilyUiTests
{
    // The keys the page's music starts with: its first moment's.
    private static int[] Opening(IRenderedComponent<ExercisePractice> page)
    {
        var notes = page.FindComponent<PlayAlong>().Instance.Music!.Notes;
        return [.. notes.Where(n => n.Tick == notes[0].Tick).Select(n => n.Midi)];
    }

    private static Task Tap<T>(IRenderedComponent<T> page, string selector) where T : IComponent => page.InvokeAsync(() => page.Find(selector).ClickAsync(new MouseEventArgs()));

    // What's kept of the bounce, once it's as asked: a tap's save finishes after the screen has drawn what was tapped.
    private static async Task<ExerciseChoice?> Kept(ComponentHost host, Func<ExerciseChoice?, bool> done)
    {
        var kept = await host.Store.GetTrackAsync<ExerciseChoice>("exercise:bounce");
        for (var i = 0; i < 50 && !done(kept); i++)
        {
            await Task.Delay(100);
            kept = await host.Store.GetTrackAsync<ExerciseChoice>("exercise:bounce");
        }
        return kept;
    }

    [Fact]
    public async Task AFamilysVariationsAreChosenOnItsPageAndKeptWithItsKeyAndHands()
    {
        await using var host = new ComponentHost();
        var page = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "bounce"));

        // It opens as the main exercise: thirds, one quick note, as its card says. Change has every option of each as a key:
        // the intervals drawn, the quick notes on numbered pads.
        page.WaitForAssertion(() => Assert.Equal([60, 64], Opening(page)));
        Assert.Empty(page.FindAll("[data-variation]"));
        await Choosing.OpenChange(page);
        Assert.Equal(["interval", "quick"], page.FindAll("[data-variation]").Select(r => r.GetAttribute("data-variation")));

        await Choosing.Tap(page, "[data-variation=interval] button[aria-label='Octaves']");
        page.WaitForAssertion(() => Assert.Equal([60, 72], Opening(page)));
        await Choosing.Tap(page, "[data-variation=quick] button[aria-label='One']");
        // One quick note comes after half a beat's rest.
        Assert.Equal(240, page.FindComponent<PlayAlong>().Instance.Music!.Notes[0].Tick);

        // Kept once its save, which follows the tap, has finished.
        var kept = await Kept(host, k => k?.Variation == "interval=octave;quick=1");
        Assert.Equal("interval=octave;quick=1", kept!.Variation);
        Assert.Equal((0, HandUse.Right), (kept.Fifths, kept.Hands));

        // The key and the hands keep the variation, and it opens that way the next time. Any key is one tap on the piano.
        await Choosing.ChooseKey(page, "G major");
        Assert.Equal("interval=octave;quick=1", (await Kept(host, k => k?.Fifths == 1))!.Variation);
        var again = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "bounce"));
        again.WaitForAssertion(() => Assert.Equal([67, 79], Opening(again)));
        // The lesson its idea is from, and what it trains, are among its words: About in its head shows them in the music's place.
        Assert.Empty(again.FindAll(".piece-about-panel"));
        await Tap(again, ".page-head [data-action=about]");
        again.WaitForElement(".piece-about-panel .exercise-steps");
        Assert.Contains("piece-frame-hidden", again.Find(".piece-frame").ClassList);
        Assert.StartsWith("https://www.youtube.com/watch?v=8QI_InPpq0s", again.Find(".exercise-lesson a").GetAttribute("href"));
    }

    [Fact]
    public async Task AVariationForTwoHandsIsOfferedOnlyWithBoth()
    {
        await using var host = new ComponentHost();
        var page = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "thirds"));
        page.WaitForAssertion(() => Assert.Equal([60, 64], Opening(page)));
        // Two options are keys to press; how the hands move against each other isn't asked of one hand.
        await Choosing.OpenChange(page);
        Assert.Equal(["where"], page.FindAll("[data-variation]").Select(r => r.GetAttribute("data-variation")));

        // Both, one tap on the bar's hands: the right hand's alone until then.
        Assert.Equal(["false", "true", "false"], page.FindAll(".play-bar .hands-choice [role=radio]").Select(b => b.GetAttribute("aria-checked")));
        await Tap(page, ".play-bar .hands-choice [data-hand=both]");
        page.WaitForAssertion(() => Assert.Equal(["where", "motion"], page.FindAll("[data-variation]").Select(r => r.GetAttribute("data-variation"))));
        Assert.Equal(["false", "false", "true"], page.FindAll(".play-bar .hands-choice [role=radio]").Select(b => b.GetAttribute("aria-checked")));
        Assert.Equal([48, 52, 60, 64], Opening(page));
        await Choosing.Tap(page, "[data-variation=motion] button[aria-label='In mirror']");
        // In mirror the left hand starts from its upper third.
        page.WaitForAssertion(() => Assert.Equal([52, 55, 60, 64], Opening(page)));
        Assert.Equal("where=place;motion=mirror", (await host.Store.GetTrackAsync<ExerciseChoice>("exercise:thirds"))!.Variation);
    }

    [Fact]
    public async Task AnExerciseThatBecameAVariationOpensAsItWasAndAPlainOneHasNoVariations()
    {
        await using var host = new ComponentHost();
        // Thumb under four fingers is the thumb family at four now; its own address still opens it.
        var four = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "thumb-four"));
        four.WaitForAssertion(() => Assert.Equal([60, 62, 64, 65, 67], four.FindComponent<PlayAlong>().Instance.Music!.Notes.Take(5).Select(n => n.Midi)));

        var three = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "thumb-three"));
        three.WaitForAssertion(() => Assert.Equal([60, 62, 64, 65, 64], three.FindComponent<PlayAlong>().Instance.Music!.Notes.Take(5).Select(n => n.Midi)));
        // Its section has its name, so the line after the title says how it's set instead of the name twice.
        Assert.Equal("Thumb crossings", three.Find(".piece-head .page-title").TextContent);
        Assert.Equal("Under 3 fingers", three.Find(".piece-head .page-kicker").TextContent);

        var plain = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        plain.WaitForAssertion(() => Assert.Equal([60], Opening(plain)));
        await Choosing.OpenChange(plain);
        Assert.Empty(plain.FindAll("[data-variation]"));
        Assert.NotEmpty(plain.FindAll(".change-panel .key-piano"));
        await Tap(plain, ".page-head [data-action=about]");
        plain.WaitForElement(".piece-about-panel .exercise-steps");
        Assert.Empty(plain.FindAll(".exercise-lesson"));
    }

    [Fact]
    public async Task TheCatalogueListsByTypeTrainsAndLevelAsTheLibraryDoesWithACardForEach()
    {
        await using var host = new ComponentHost();
        var navigation = host.Context.Services.GetRequiredService<NavigationManager>();
        var list = host.Context.Render<ExerciseList>();
        list.WaitForElement(".lib-list[aria-busy='false']");

        // It opens on the ones to start with, as cards, each with its shape, its name and when it was done.
        Assert.Equal("exercises", list.Find(".col-item[aria-current]").GetAttribute("href"));
        var first = list.Find(".ex-card");
        Assert.NotEmpty(first.QuerySelectorAll("svg.ex-shape rect"));
        Assert.False(first.QuerySelector(".exercise-done")!.ClassList.Contains("today"));

        // The catalogue's types down the left, as the Library's composers: the drills first, then the rest to play, then to read.
        Assert.Contains(list.FindAll(".col-item"), a => a.GetAttribute("href") == "exercises?show=hanon");
        Assert.Equal(Exercises.Sections.Select(s => $"exercises?type={s.Key}").Order(), list.FindAll(".col-item[href*='?type=']").Select(a => a.GetAttribute("href")).Order());

        // Each drill family has a single card even if its options use multiple generators.
        navigation.NavigateTo("exercises?type=drills");
        var drills = host.Context.Render<ExerciseList>();
        drills.WaitForElement(".lib-list[aria-busy='false']");
        Assert.Equal(ExerciseCatalogue.Main.Where(e => e.Kind == ExerciseKind.Drill).Select(e => e.Id), drills.FindAll(".ex-card").Select(n => n.GetAttribute("data-exercise")));
        Assert.Equal("drills/notes", drills.Find("[data-exercise='notes']").GetAttribute("href"));

        // A family is tagged as one that varies.
        navigation.NavigateTo("exercises?type=double");
        var doubles = host.Context.Render<ExerciseList>();
        doubles.WaitForElement(".lib-list[aria-busy='false']");
        Assert.Equal(ExerciseCatalogue.Main.Where(e => e.Section == "double").Select(e => e.Id), doubles.FindAll(".ex-card").Select(n => n.GetAttribute("data-exercise")));

        // Listed by what they train, as the Library's by kinds: the focus chosen, and the list beside it kept that way.
        navigation.NavigateTo("exercises?trains=wrist");
        var wrist = host.Context.Render<ExerciseList>();
        wrist.WaitForElement(".lib-list[aria-busy='false']");
        Assert.Contains("by=skills", wrist.Find(".col-by a[aria-current]").GetAttribute("href"));
        Assert.Equal(ExerciseCatalogue.Playable.Where(e => ExerciseCatalogue.Options(e.Id).Any(o => ExerciseFocus.Trains(o.TargetId, "wrist"))).Select(e => e.Id).Order(), wrist.FindAll(".ex-card").Select(n => n.GetAttribute("data-exercise")).Order());
        Assert.Equal(ExerciseFocus.All.Count, wrist.FindAll(".lib-list .col-item[href*='trains=']").Count);

        // The search looks across them all.
        await wrist.InvokeAsync(() => wrist.Find(".head-search").InputAsync(new ChangeEventArgs { Value = "pedal" }));
        wrist.WaitForElement("[data-exercise='pedal-changes']");
    }
}
