using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Music;
using Prima.UI.Components;
using Prima.UI.Host;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

/// <summary>
/// The tablet's click knows when its beats really sound only once its audio's timestamp comes, a moment after it starts; until
/// then they're guessed as though the speaker had no delay, too early by it. What shows the beats keeps to the ones that sound:
/// the cursor waits for them, and it and the count-in move when they do.
/// </summary>
public class ClickSettlingTests
{
    private static (ComponentHost Host, SetClock Clock, IRenderedComponent<PlayAlong> View) Running(int settlingMs, int delayMs)
    {
        var (piano, clock) = (new TestPiano(plugged: true), new SetClock { NowNs = 1_000_000_000 });
        var host = new ComponentHost(keyboard: piano, clock: clock);
        var grid = (GridClick)host.Context.Services.GetRequiredService<IClick>();
        (grid.Settling, grid.Delay) = (TimeSpan.FromMilliseconds(settlingMs), TimeSpan.FromMilliseconds(delayMs));
        var key = new Prima.Core.Music.Key(0);
        var score = new Score(key, new Meter(4, 4), [.. Enumerable.Range(1, 2).Select(b =>
            new Bar(b, [new Voice(1, [new Notes($"n{b}", 0, 1920, [new Tone($"t{b}", key.Spell(60 + b))])])]))]);
        var sheet = host.Context.Render<Sheet>(p => p.Add(c => c.Mei, MeiWriter.Write(score)));
        var view = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "settling").Add(c => c.Music, new PlayMusic(score, score.Expected()))
            .Add(c => c.Ask, PlayMode.InTime).Add(c => c.SheetOf, () => sheet.Instance));
        view.WaitForAssertion(() => Assert.Equal(PlayMode.InTime, view.Instance.Mode));
        return (host, clock, view);
    }

    // Whether the sheets were given beat times by this call, moved by about these ms (any, for none), as the browser had them.
    private static bool Given(ComponentHost host, string call, double? ms = null)
    {
        lock (host.Browser.BeatTimes) return host.Browser.BeatTimes.Any(t => t.Call == call && (ms is not { } by || Math.Abs(t.Ms - by) < 0.5));
    }

    // What's given the browser comes without the page being drawn again, so it's looked for every 50 ms, for up to five seconds.
    private static async Task Eventually(Func<bool> done)
    {
        for (var tries = 0; tries < 100 && !done(); tries++) await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);
        Assert.True(done());
    }

    [Fact]
    public async Task The_cursor_and_the_count_in_move_with_the_clicks_beats_once_its_audio_says_when_they_sound()
    {
        var (host, clock, view) = Running(settlingMs: 400, delayMs: 150);
        await using var _ = host;
        await view.InvokeAsync(() => view.Instance.Start());

        // Still guessed after a second, the cursor goes on the guess...
        await Eventually(() => Given(host, "cursorStart"));
        Assert.False(Given(host, "cursorShift"));

        // ...and when the audio says its beats sound 150 ms later, it and the count-in move 150 ms later with them.
        clock.NowNs += 500_000_000;
        await Eventually(() => Given(host, "cursorShift", 150) && Given(host, "shift", 150));
        await view.InvokeAsync(() => view.Instance.Stop());
    }

    [Fact]
    public async Task A_cursor_waits_for_the_clicks_beats_to_sound_before_it_moves()
    {
        var (host, clock, view) = Running(settlingMs: 300, delayMs: 150);
        await using var _ = host;
        var starting = view.InvokeAsync(() => view.Instance.Start());

        // The audio's timestamp comes while the cursor waits: it goes on the beats as they sound, so it needn't move after.
        await Task.Delay(300, Xunit.TestContext.Current.CancellationToken);
        clock.NowNs += 400_000_000;
        await starting;
        await Eventually(() => Given(host, "cursorStart"));
        // Its first moment is due when the click's beat after the count-in sounds, not 150 ms before.
        var click = host.Context.Services.GetRequiredService<Click>();
        Assert.False(click.Approximate);
        var due = (click.BeatTime(click.Plan!.FirstMusicBeat) - clock.NowNs) / 1e6;
        Assert.Equal(due, host.Browser.BeatTimes.First(t => t.Call == "cursorStart").Ms, 1.0);
        await Task.Delay(400, Xunit.TestContext.Current.CancellationToken);
        Assert.False(Given(host, "cursorShift"));
        await view.InvokeAsync(() => view.Instance.Stop());
    }
}
