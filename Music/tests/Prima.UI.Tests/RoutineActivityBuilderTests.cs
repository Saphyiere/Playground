using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Routines;
using Key = Prima.Core.Music.Key;

namespace Prima.UI.Tests;

public class RoutineActivityBuilderTests
{
    [Fact]
    public async Task Saved_personal_passages_still_open_on_the_original_bars()
    {
        await using var host = new ComponentHost();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var mine = await service.MakeAsync("Etude");
        var piece = await host.AddPiece(bars: 5);
        var view = host.Context.Render<RoutineActivityBuilder>(p => p.Add(c => c.OnAdd,
            async item => { await service.SaveAsync(mine with { Items = [item] }); }));
        view.WaitForElement("[data-action=activity-builder]").Click();
        await view.InvokeAsync(() => view.Find("#activity-kind").ChangeAsync("source"));
        await view.InvokeAsync(() => view.Find($"[data-piece={piece.Id}]").ClickAsync(new MouseEventArgs()));
        await view.InvokeAsync(() => view.Find("#activity-last").ChangeAsync("4"));
        await view.InvokeAsync(() => view.Find("#activity-first").ChangeAsync("3"));
        await view.InvokeAsync(() => view.Find("[data-action=activity-add]").ClickAsync(new MouseEventArgs()));
        var item = Assert.Single((await service.GetDefinitionAsync(mine.Revision))!.Items);
        var day = await service.DayAsync(mine.Revision);
        Assert.Equal(item.Recipe.Id, Assert.Single(day!.Items).ItemId);
        var execution = await service.BeginExecutionAsync(day.Id, item.Recipe.Id);
        var practice = host.Context.Render<RoutinePlay>(p => p.Add(c => c.ExecutionId, execution.Id));
        practice.WaitForElement("a[href='library/test?bar=3']");
        var music = practice.FindComponent<PlayAlong>().Instance.Music!;
        Assert.Equal(2, music.Score.Bars.Count);
        Assert.Equal([60, 60], music.Notes.Select(n => n.Midi));
        Assert.Equal(0, host.Claude.Calls);
    }

    [Theory]
    [InlineData("source", 0)]
    [InlineData("jump", 2)]
    [InlineData("chord-shapes", 1)]
    [InlineData("chord-changes", 2)]
    [InlineData("accompaniment", 0)]
    [InlineData("rhythm", 0)]
    [InlineData("coordination", 0)]
    public async Task SelectedMusicIsCompiledLocallyAndKeepsTheSameNotesAtPractice(string kind, int sourceEvents)
    {
        await using var host = new ComponentHost();
        var piece = await host.AddPiece();
        var key = new Key(0);
        var score = new Score(key, new Meter(4, 4), [.. Enumerable.Range(1, 3).Select(i =>
            new Bar(i, [
                new Voice(1, [new Notes($"r{i}", 0, Ticks.Whole,
                    [new Tone($"a{i}", key.Spell(48 + 7 * i)), new Tone($"b{i}", key.Spell(52 + 7 * i))])]),
                new Voice(2, [new Notes($"l{i}", 0, Ticks.Whole, [new Tone($"c{i}", key.Spell(36 + i))])]),
            ]))]);
        var mei = MeiWriter.Write(score);
        await host.Store.SavePieceAsync(piece, mei, []);
        PreparedRoutineItem? kept = null;
        var view = host.Context.Render<RoutineActivityBuilder>(p => p.Add(c => c.OnAdd, item => kept = item));
        view.Find("[data-action=activity-builder]").Click();
        await view.InvokeAsync(() => view.Find("#activity-kind").ChangeAsync(kind));
        await view.InvokeAsync(() => view.Find("[data-piece=test]").ClickAsync(new MouseEventArgs()));
        view.Find("#activity-first").Change("2");
        view.Find("#activity-last").Change("3");
        if (sourceEvents > 0)
        {
            Assert.True(view.Find("[data-action=activity-add]").HasAttribute("disabled"));
            view.Find("#activity-event").Change(view.FindAll("#activity-event option")[1].GetAttribute("value"));
        }
        await view.InvokeAsync(() => view.Find("[data-action=activity-add]").ClickAsync(new MouseEventArgs()));
        Assert.Empty(view.FindAll("[role=alert]"));
        Assert.NotNull(kept);
        Assert.Equal(RoutineCompiler.SourceRevision(mei), kept.SourceRevision);
        Assert.Equal(sourceEvents, kept.Recipe.SourceEventIds.Count);
        Assert.Equal(kind == "rhythm" ? "time" : "wait", kept.Recipe.Mode);
        Assert.Equal("test", kept.Guide!.PieceId);
        var played = MeiReader.Read(kept.Mei).Expected().Select(n => n.Midi).ToList();
        Assert.NotEmpty(played);
        Assert.DoesNotContain(55, played);
        Assert.DoesNotContain(37, played);
        if (kind == "rhythm") Assert.All(played, midi => Assert.Equal(60, midi));
        else if (kind == "accompaniment") Assert.Equal([38, 39], played);
        else Assert.Contains(62, played);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var mine = await service.MakeAsync("My practice", [kept]);
        await host.Store.SavePieceAsync(piece, MeiWriter.Write(score.Excerpt(1, 1)), []);
        var day = await service.DayAsync(mine.Revision);
        var opened = await service.BeginExecutionAsync(day!.Id, kept.Recipe.Id);
        Assert.Equal(kept.Mei, opened.Item.Mei);
        var practice = host.Context.Render<RoutinePlay>(p => p.Add(c => c.ExecutionId, opened.Id));
        practice.WaitForElement("a[href='library/test']");
        Assert.Equal(played, practice.FindComponent<PlayAlong>().Instance.Music!.Notes.Select(n => n.Midi));
        Assert.Equal(0, host.Claude.Calls);
    }

    [Theory]
    [InlineData("reading", "reading")]
    [InlineData("echo", "echo")]
    [InlineData("rest", "reflect")]
    [InlineData("self", "reflect")]
    public async Task AdditionalActivitiesKeepTheirOwnIdentityAndInstructions(string kind, string expectedKind)
    {
        await using var host = new ComponentHost();
        List<PreparedRoutineItem> added = [];
        var view = host.Context.Render<RoutineActivityBuilder>(p => p.Add(c => c.OnAdd, item => added.Add(item)));
        for (var i = 1; i <= 2; i++)
        {
            await view.InvokeAsync(() => view.Find("[data-action=activity-builder]").ClickAsync(new MouseEventArgs()));
            await view.InvokeAsync(() => view.Find("#activity-kind").ChangeAsync(kind));
            await view.InvokeAsync(() => view.Find("#activity-minutes").ChangeAsync(i.ToString()));
            if (kind == "self") await view.InvokeAsync(() => view.Find("#activity-prompt").InputAsync($"My question {i}"));
            if (kind is "reading" or "echo") await view.InvokeAsync(() => view.Find("#activity-level").ChangeAsync(i.ToString()));
            await view.InvokeAsync(() => view.Find("[data-action=activity-add]").ClickAsync(new MouseEventArgs()));
        }
        Assert.Equal(2, added.Select(a => a.Recipe.Id).Distinct().Count());
        Assert.Equal([1, 2], added.Select(a => a.Recipe.Minutes));
        Assert.All(added, item => Assert.Equal(expectedKind, item.Recipe.Kind));
        if (kind == "self") Assert.Equal(["My question 1", "My question 2"], added.Select(a => a.Recipe.Purpose));
        if (kind is "reading" or "echo") Assert.Equal([1, 2], added.Select(a => a.Recipe.Step));
        Assert.Equal(0, host.Claude.Calls);
    }

    [Fact]
    public async Task ChangingTheSourceCannotRetainAnInvalidRangeOrAnUnconfirmedHandAssignment()
    {
        await using var host = new ComponentHost();
        var piece = await host.AddPiece(bars: 10);
        await host.Store.SavePieceAsync(piece with { Format = "midi" }, await host.Store.GetMeiAsync(piece.Id), []);
        PreparedRoutineItem? kept = null;
        var view = host.Context.Render<RoutineActivityBuilder>(p => p.Add(c => c.OnAdd, item => kept = item));
        view.Find("[data-action=activity-builder]").Click();
        await view.InvokeAsync(() => view.Find("#activity-kind").ChangeAsync("source"));
        await view.InvokeAsync(() => view.Find("[data-piece=test]").ClickAsync(new MouseEventArgs()));
        Assert.True(view.Find("[data-action=activity-add]").HasAttribute("disabled"));
        await view.InvokeAsync(() => view.Find("[data-action=activity-confirm-hands]").ClickAsync(new MouseEventArgs()));
        view.Find("#activity-last").Change("10");
        Assert.True(view.Find("[data-action=activity-add]").HasAttribute("disabled"));
        view.Find("#activity-first").Change("4");
        Assert.False(view.Find("[data-action=activity-add]").HasAttribute("disabled"));
        view.Find("[data-action=activity-clear]").Click();
        Assert.True(view.Find("[data-action=activity-add]").HasAttribute("disabled"));
        Assert.Null(kept);
        Assert.Equal(0, host.Claude.Calls);
    }
}
