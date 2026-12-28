using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class DrillPracticeTests
{
    [Fact]
    public async Task Chosen_fifths_open_in_the_piece_player_and_a_fresh_score_preserves_the_previous_performance()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true, true), clock: new SetClock());
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "intervals"));
        view.WaitForElement(".choice-change");
        await Choosing.Tap(view, "[data-interval='5']");
        await Choosing.Tap(view, "[data-direction='down']");
        await Choosing.Tap(view, "[data-range='15']");
        await Choosing.Tap(view, "[data-bars='4']");
        await Choosing.ChooseKey(view, "G major");
        await Choosing.Tap(view, ".change-done");
        var piece = view.FindComponent<Piece>().Instance;
        var original = piece.HostMusic;
        var player = view.FindComponent<PlayAlong>().Instance;
        await view.InvokeAsync(() => player.HandChanged.InvokeAsync(HandUse.Left));
        var music = player.Music!;
        Assert.Equal(1, music.Score.Key.Fifths);
        Assert.Equal(8, music.Notes.Count);
        Assert.All(music.Notes, n => Assert.Equal(2, n.Staff));
        foreach (var pair in music.Notes.Chunk(2))
            Assert.Equal(-4, music.Score.Key.Spell(pair[1].Midi).Diatonic - music.Score.Key.Spell(pair[0].Midi).Diatonic);

        await view.InvokeAsync(() => player.TempoChanged.InvokeAsync(72));
        await view.InvokeAsync(() => player.Start());
        Assert.True(view.Find("[data-action=new-music]").HasAttribute("disabled"));
        var run = host.Context.Services.GetRequiredService<SessionRegistry>().Current!;
        var played = music.Notes.Where((_, i) => i != 1).Select(note =>
        {
            var at = run.TimeAt(note.Tick / (double)music.BeatTicks);
            return new PlayedNote(note.Midi, at, at + 100_000_000, 76);
        }).ToList();
        run.Perform(played);
        view.WaitForAssertion(() => Assert.False(view.Find("[data-action=new-music]").HasAttribute("disabled")));
        var attempt = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.FromDateTime(DateTime.Now), "intervals"));
        var saved = Assert.Single(await host.Store.GetPieceRunsAsync(includeActivities: true)).Run;
        Assert.Equal(7, saved.Right);
        Assert.Equal(8, saved.Notes);
        Assert.True(saved.InTime);
        Assert.Equal(72, saved.Tempo);
        Assert.Equal(7, JsonDocument.Parse(attempt.Played).RootElement.GetArrayLength());
        var settings = JsonSerializer.Deserialize<DrillPassageOptions>(attempt.Settings!)!;
        Assert.Equal((5, "down", HandUse.Left, 1), (settings.Interval, settings.Direction, settings.Hands, settings.Fifths));
        Assert.NotNull(attempt.Seed);
        var marks = JsonDocument.Parse((await host.Store.GetRunMarksAsync([attempt.Id]))[attempt.Id]).RootElement;
        Assert.Equal(music.Notes[1].Id, marks.GetProperty("other")[0][0].GetString());
        Assert.Equal("missed", marks.GetProperty("other")[0][1].GetString());

        await view.InvokeAsync(() => piece.Chose(3));
        Assert.False(piece.FromFirstBar);
        await view.Find("[data-action=new-music]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.True(piece.FromFirstBar));
        Assert.NotEqual(original, piece.HostMusic);
        Assert.Equal(original, await host.Store.GetRunScoreAsync(saved.ScoreRevision!));
        Assert.Null(await host.Store.GetPieceAsync(piece.Id));
        Assert.Empty(await host.Store.GetPieceRunsAsync());
        var reopened = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "intervals"));
        reopened.WaitForAssertion(() => Assert.Equal(piece.HostMusic, reopened.FindComponent<Piece>().Instance.HostMusic));
        reopened.WaitForAssertion(() => Assert.Equal(72, reopened.FindComponent<PlayAlong>().Instance.Tempo));
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo($"history?run={attempt.Id}");
        var history = host.Context.Render<PracticeHistory>();
        history.WaitForAssertion(() => Assert.Single(history.FindComponents<LookBack>()));
        await history.InvokeAsync(() => history.FindComponent<LookBack>().Instance.OnViewBar.InvokeAsync(1));
        history.WaitForAssertion(() => Assert.Equal(original, history.FindComponent<Sheet>().Instance.Mei));
    }

    [Theory]
    [InlineData("ledger")]
    [InlineData("geography")]
    [InlineData("keys")]
    [InlineData("chords")]
    public async Task Single_questions_and_metered_music_use_different_judges(string drill)
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true));
        await host.Store.SetSettingAsync($"Drill.Mode.{drill}", "questions");
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, drill));
        view.WaitForAssertion(() => Assert.NotNull(registry.DrillAnswer));
        Assert.Single(registry.DrillAnswer!(true));
        await view.WaitForElement("[data-action=play-passage]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<Piece>().Instance.MusicNow));
        Assert.Null(registry.DrillAnswer);
        var music = view.FindComponent<PlayAlong>().Instance.Music!;
        Assert.True(music.Score.Bars.Count >= 2);
        Assert.True(music.Notes.Count > 1);
        Assert.Equal(music.Notes.Count, music.Notes.DistinctBy(n => n.Id).Count());
        await view.Find("[data-action=questions]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.NotNull(registry.DrillAnswer));
        Assert.Empty(view.FindComponents<PlayAlong>());
        Assert.Empty(await host.Store.GetAttemptsAsync(DateOnly.FromDateTime(DateTime.Now), drill));
    }

    [Fact]
    public async Task Routine_wait_mode_keeps_one_partial_attempt_and_does_not_advance_on_stop()
    {
        var piano = new TestPiano(true);
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        var activity = OwnRoutines.Activity(Exercises.Find("intervals")!);
        var routine = await service.MakeAsync("Study", [activity]);
        var day = (await service.DayAsync(routine.Revision))!;
        var nav = host.Context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo(await service.OpenAsync(day.Id, activity.Recipe.Id));
        await host.Store.SetSettingAsync(PlayAlong.ModeKeyOf("intervals"), "wait");
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "intervals"));
        view.WaitForElement("[data-routine-context]");
        var player = view.FindComponent<PlayAlong>().Instance;
        var note = player.Music!.Notes[0];
        await view.InvokeAsync(() => player.Start());
        await view.InvokeAsync(() => piano.Play(note.Midi, clock.NowNs += 200_000_000));
        await view.InvokeAsync(player.StopAndSaveAsync);
        await view.InvokeAsync(player.StopAndSaveAsync);
        var run = Assert.Single(await host.Store.GetPieceRunsAsync(includeActivities: true)).Run;
        Assert.False(run.InTime);
        Assert.True(run.Stopped);
        Assert.Equal(1, run.Right);
        var execution = Assert.Single(await host.Store.GetRoutineExecutionsAsync(routine.Revision));
        Assert.Equal(0, execution.CompletedPasses);
        Assert.Equal([run.Id], await host.Store.GetRoutineAttemptIdsAsync(routine.Revision, activity.Recipe.Id));
        Assert.Null(await host.Store.GetTrackAsync<DrillTrack>("drill:intervals"));
    }
}
