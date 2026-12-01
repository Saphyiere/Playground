using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Music;
using Prima.Core.Timing;
using Prima.UI.Components;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

/// <summary>A key two voices share at one moment is struck once: as it's played, both voices' notes are marked by that one key.</summary>
public class SharedKeyTests
{
    // One bar: the upper voice's B4 half note and the lower voice's B4 quarter on beat 1, one key; then A4, and C5 over G4.
    private static Score OneKeyTwoVoices()
    {
        static Notes N(string id, int beat, int beats, Step step, int octave) => new(id, beat * Ticks.Quarter, beats * Ticks.Quarter, [new Tone(id, new Spelled(step, 0, octave))]);
        return new Score(new Prima.Core.Music.Key(0), new Meter(4, 4),
            [new Bar(1, [new Voice(1, [N("top", 0, 2, Step.B, 4), N("c5", 2, 2, Step.C, 5)], 1), new Voice(1, [N("low", 0, 1, Step.B, 4), N("a4", 1, 1, Step.A, 4), N("g4", 2, 2, Step.G, 4)], 2)])]);
    }

    [Fact]
    public async Task OneKeyForTwoVoicesMarksBothAsItsPlayed()
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock());
        await using var host = new ComponentHost(keyboard: piano, clock: clock);
        var score = OneKeyTwoVoices();
        var sheet = host.Context.Render<Sheet>(p => p.Add(c => c.Mei, MeiWriter.Write(score)));
        var view = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "shared-key").Add(c => c.Music, new PlayMusic(score, score.Expected())).Add(c => c.SheetOf, () => sheet.Instance)
            .Add(c => c.Tempo, 60).Add(c => c.Ask, PlayMode.InTime));
        view.WaitForAssertion(() => Assert.Equal(PlayMode.InTime, view.Instance.Mode));
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();

        await view.InvokeAsync(() => view.Instance.Start());
        var run = registry.Current!;
        // Every key once at its beat: B4 once, for both voices.
        foreach (var (midi, beat, _) in run.Expected.DistinctBy(n => (n.Midi, n.Beat)))
        {
            clock.NowNs = run.TimeAt(beat);
            await view.InvokeAsync(() => piano.Play(midi, clock.NowNs));
            await view.InvokeAsync(() => { });
        }

        view.WaitForAssertion(() => Assert.Contains("low", host.Browser.MarkedLive));
        Assert.Contains("top", host.Browser.MarkedLive);
    }
}
