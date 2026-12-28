using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

public class DrillTargetTests
{
    private static async Task ChooseHand(IRenderedComponent<ExercisePractice> view, string hand)
    {
        var selector = $".hands-choice [data-hand={hand}]";
        view.WaitForElement(selector);
        await view.InvokeAsync(() => view.Find(selector).ClickAsync(new MouseEventArgs()));
    }

    private static async Task PlayLeft(IRenderedComponent<ExercisePractice> view, ComponentHost host, int count)
    {
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var player = view.FindComponent<PlayAlong>().Instance;
        view.WaitForAssertion(() =>
        {
            Assert.Equal(count, player.Music!.Notes.Count);
            Assert.All(player.Music.Notes, n => Assert.Equal(2, n.Staff));
        });
        var written = view.FindComponent<Piece>().Instance.HostMusic;
        var pieceId = "exercise-" + view.Instance.Id;
        var before = (await host.Store.GetPieceRunsAsync(pieceId)).Count;
        await view.InvokeAsync(() => player.Start());
        var session = registry.Current!;
        Assert.Equal(player.Music!.Notes.Select(n => n.Midi), session.Expected.Select(n => n.Midi));
        session.Perform([.. session.Expected.Select(n => new PlayedNote(n.Midi, session.TimeAt(n.Beat), session.TimeAt(n.Beat + n.Beats), 80))]);
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlaySummary>().Instance.Outcome?.InTime));
        var saved = await host.Store.GetPieceRunsAsync(pieceId);
        for (var tries = 0; saved.Count <= before && tries < 100; tries++)
        {
            await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);
            saved = await host.Store.GetPieceRunsAsync(pieceId);
        }
        Assert.Equal(before + 1, saved.Count);
        var run = saved.Last().Run;
        Assert.Equal("left", run.Hands);
        Assert.Equal(count, run.Right);
        Assert.Equal(written, await host.Store.GetRunScoreAsync(run.ScoreRevision!));
    }

    [Theory]
    [InlineData("cadence", 5)]
    [InlineData("cadence-far", 5)]
    [InlineData("four-chords", 9)]
    public async Task Left_hand_chord_and_bass_runs_have_distinct_targets_and_reopen_as_chosen(string id, int attacks)
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true), clock: new SetClock());
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        await ChooseHand(view, "left");
        await PlayLeft(view, host, 3 * attacks);
        await Choosing.Tap(view, "[data-part=bass]");
        await Choosing.Tap(view, ".change-done");
        await PlayLeft(view, host, attacks);
        await Choosing.Tap(view, "[data-part=chords]");
        await Choosing.ChooseKey(view, "G major");
        await Choosing.Tap(view, ".change-done");
        await PlayLeft(view, host, 3 * attacks);
        var scores = await host.Store.GetPieceRunsAsync("exercise-" + id);
        Assert.Equal(3, scores.Select(v => v.Run.ScoreRevision).Distinct().Count());
        var reopened = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        reopened.WaitForAssertion(() => Assert.Equal(view.FindComponent<Piece>().Instance.HostMusic, reopened.FindComponent<Piece>().Instance.HostMusic));
        reopened.WaitForAssertion(() =>
        {
            var music = reopened.FindComponent<PlayAlong>().Instance.Music!;
            Assert.Equal(new Prima.Core.Music.Key(1), music.Score.Key);
            Assert.Equal(3 * attacks, music.Notes.Count);
            Assert.All(music.Notes, n => Assert.Equal(2, n.Staff));
        });
    }

    [Theory]
    [InlineData("slur-walk", 29)]
    [InlineData("trill-bursts", 81)]
    public async Task Left_hand_finger_selector_drives_the_music_when_switching_and_reopening(string id, int count)
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true), clock: new SetClock());
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        await ChooseHand(view, "left");
        foreach (var pair in new[] { 1, 4 })
        {
            await Choosing.OpenChange(view);
            await view.InvokeAsync(() => view.FindAll("[data-variation=fingers] button")[pair - 1].ClickAsync(new MouseEventArgs()));
            await Choosing.Tap(view, ".change-done");
            view.WaitForAssertion(() => Assert.Equal([pair + 1, pair], view.FindComponent<PlayAlong>().Instance.Music!.Notes.Take(2).Select(n => n.Finger!.Value)));
            await PlayLeft(view, host, count);
        }
        await ChooseHand(view, "both");
        view.WaitForAssertion(() => Assert.Equal(count * 2, view.FindComponent<PlayAlong>().Instance.Music!.Notes.Count));
        await ChooseHand(view, "left");
        view.WaitForAssertion(() => Assert.Equal([5, 4], view.FindComponent<PlayAlong>().Instance.Music!.Notes.Take(2).Select(n => n.Finger!.Value)));
        var reopened = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, id));
        reopened.WaitForAssertion(() => Assert.Equal([5, 4], reopened.FindComponent<PlayAlong>().Instance.Music!.Notes.Take(2).Select(n => n.Finger!.Value)));
    }

    [Fact]
    public async Task Pedal_changes_offer_left_hand_music_with_the_pedal_events_intact()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true), clock: new SetClock());
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "pedal-changes"));
        await ChooseHand(view, "left");
        await PlayLeft(view, host, 12);
        var result = view.FindComponent<PlaySummary>().Instance.Outcome!.InTime!;
        Assert.Equal(4, result.Pedal.Count);
        Assert.All(result.Pedal, p => Assert.Equal(Pedalling.NotPressed, p.Outcome));
    }

    [Fact]
    public async Task Changing_hands_revoices_four_note_chords_without_losing_the_hand_switch()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true, true), clock: new SetClock());
        await host.Store.SetSettingAsync("Drill.Mode.chords", "music");
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "chords"));
        view.WaitForElement(".choice-change");
        await Choosing.Tap(view, "[data-step='4']");
        await Choosing.Tap(view, "[data-bars='2']");
        await Choosing.Tap(view, ".change-done");
        var player = view.FindComponent<PlayAlong>().Instance;
        foreach (var hands in new[] { HandUse.Right, HandUse.Together, HandUse.Left, HandUse.Right })
        {
            await view.InvokeAsync(() => player.HandChanged.InvokeAsync(hands));
            view.WaitForAssertion(() =>
            {
                var music = player.Music!;
                Assert.Equal(2, music.Score.Expected().Select(n => n.Staff).Distinct().Count());
                Assert.Equal(16, music.Notes.Count);
                foreach (var chord in music.Notes.GroupBy(n => n.Tick))
                {
                    Assert.Equal(4, chord.Select(n => n.Midi).Distinct().Count());
                    Assert.Equal(hands switch { HandUse.Left => 0, HandUse.Right => 4, _ => 2 }, chord.Count(n => n.Staff == 1));
                }
            });
            var choice = await host.Store.GetTrackAsync<DrillMusicChoice>(DrillMusicChoice.Track("chords"));
            Assert.Equal(hands, choice!.Options.Hands);
        }
    }

    [Fact]
    public async Task Fixed_jump_size_survives_reopening_and_a_new_range_resets_it()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(true, true), clock: new SetClock());
        await host.Store.SetSettingAsync("Drill.Mode.geography", "music");
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "geography"));
        view.WaitForElement(".choice-change");
        await Choosing.Tap(view, "[data-step='4']");
        await Choosing.Tap(view, "[data-variation='jump'] [data-value='near']");
        await Choosing.Tap(view, "[data-direction='down']");
        await Choosing.Tap(view, ".change-done");
        var saved = await host.Store.GetTrackAsync<DrillMusicChoice>(DrillMusicChoice.Track("geography"));
        Assert.Equal(8, saved!.Options.Jump);
        var reopened = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "geography"));
        reopened.WaitForAssertion(() =>
        {
            var notes = reopened.FindComponent<PlayAlong>().Instance.Music!.Notes;
            Assert.NotEmpty(notes);
            Assert.All(notes.Chunk(2), pair => Assert.Equal(12, pair[0].Midi - pair[1].Midi));
        });
        await Choosing.Tap(reopened, "[data-step='2']");
        var choice = await host.Store.GetTrackAsync<DrillMusicChoice>(DrillMusicChoice.Track("geography"));
        Assert.Equal(0, choice!.Options.Jump);
        var intervals = reopened.FindComponent<PlayAlong>().Instance.Music!.Notes.Chunk(2).Select(p => p[0].Midi - p[1].Midi).ToHashSet();
        Assert.True(intervals.SetEquals([5, 7]));
    }

    [Fact]
    public async Task Identifying_tonics_one_octave_higher_completes_the_set_correctly()
    {
        var piano = new TestPiano(true);
        var clock = new SetClock();
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        await host.Store.SetSettingAsync("Drill.Mode.keys", "questions");
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var view = host.Context.Render<ItemDrill>(p => p.Add(c => c.Key, "keys"));
        view.WaitForAssertion(() => Assert.NotNull(registry.DrillAnswer));
        for (var item = 0; item < 8; item++)
        {
            var sheet = view.FindComponent<Sheet>().Instance;
            await view.InvokeAsync(() => sheet.OnPainted.InvokeAsync(clock.NowNs));
            var answer = registry.DrillAnswer!;
            var root = Assert.Single(Assert.Single(answer(true)));
            await view.InvokeAsync(() => piano.Play(root + 12, clock.NowNs += 500_000_000));
            view.WaitForAssertion(() => Assert.NotSame(answer, registry.DrillAnswer), TimeSpan.FromSeconds(5));
        }
        Assert.Null(registry.DrillAnswer);
        var track = await host.Store.GetTrackAsync<DrillTrack>("drill:keys");
        Assert.Equal(1d, track!.LastResult);
    }
}
