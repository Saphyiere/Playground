using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.Core.Scoring;
using Prima.UI.Components;

namespace Prima.UI.Practice;

/// <summary>A scale or arpeggio from tonic to tonic. The last attack also opens the next performance.</summary>
public sealed class TechniqueCycle(PlayMusic original, ExerciseSet set)
{
    public PlayOutcome? Last { get; private set; }
    public int Completed { get; private set; }
    public int Bars { get; private set; }
    public int Copies { get; private set; }
    private int evaluated;
    private readonly long length = original.Notes[^1].Tick;
    private readonly int step = original.Notes[0].Length;
    private readonly HashSet<string> finalNotes = original.Notes.Where(n => n.Tick == original.Notes[^1].Tick).Select(n => n.WrittenId).ToHashSet();
    private IReadOnlyList<ExpectedNote> joined = [];

    public IEnumerable<SheetMark> AtReturn(IEnumerable<SheetMark> marks) => marks.Where(m => finalNotes.Contains(m.Id));

    // The first tonic is a pickup outside the signs. The repeat begins on the following
    // note and ends after the returning tonic, at the same pulse as the other notes.
    public static Score Notation(Score source)
    {
        var first = source.Bars[0];
        var step = first.Voices[0].Events[0].Length;
        var pickup = new Bar(0, [.. first.Voices.Select(v => v with { Events = [v.Events[0]] })]) { Length = step };
        var bars = new List<Bar> { pickup };
        foreach (var bar in source.Bars)
        {
            var offset = bar == first ? step : 0;
            var voices = new List<Voice>();
            foreach (var voice in bar.Voices)
            {
                var notes = voice.Events.OfType<Notes>().Where(n => n.Start >= offset);
                voices.Add(voice with { Events = [.. notes.Select(n => n with { Start = n.Start - offset, Length = step })] });
            }
            var duration = voices.SelectMany(v => v.Events).Max(n => n.Start + n.Length);
            bars.Add(bar with { Voices = voices, Length = duration, RepeatStart = bar == first, RepeatEnd = bar == source.Bars[^1] });
        }
        // A seamless pass need not fill a whole number of 4/4 bars. Print the note values and repeat signs without a metre.
        return source with { Bars = bars, ShowMeter = false };
    }

    public PlayMusic Schedule(double tempo, bool listen = false)
    {
        var score = Notation(original.Score);
        Bars = score.Bars.Count;
        Copies = listen ? 1 : original.TimesRound(tempo);
        if (!listen && set.Rule.Goal == RepeatGoal.Completed) Copies = Math.Min(Copies, set.Rule.Count - set.Progress);
        var body = Enumerable.Range(1, Bars - 1);
        int[] order = [0, .. Enumerable.Repeat(body, Copies).SelectMany(b => b)];
        var hands = original.Notes.Select(n => n.Staff).ToHashSet();
        var played = score.Performed(order);
        var from = score.BarStarts().First().Start;
        var ticks = (double)original.BeatTicks;
        var notes = played.Where(n => hands.Contains(n.Staff)).ToArray();
        var accompaniment = original.PianoPart is null ? null : played.Where(n => !hands.Contains(n.Staff));
        var other = accompaniment?.Select(n => (n.Midi, (n.Tick - from) / ticks, n.Sounds / ticks)).ToList();
        joined = [.. original.Notes.Select(n => n.Tick == length ? n with { Length = step } : n)];
        return new PlayMusic(score, notes, from) { PianoPart = other, Order = order };
    }

    // Score each pass once, including its returning tonic. Both passes see that attack, never their neighbours' other notes.
    public void ScoreThrough(PlaySession run, long now, double tempo, double offsetMs, bool ending)
    {
        var ticks = (double)original.BeatTicks;
        var beatNs = 60e9 / tempo;
        var halfStep = Math.Min(Grading.WindowNs(beatNs), step * beatNs / ticks / 2);
        var offset = offsetMs * 1e6;
        IReadOnlyList<PlayedNote>? played = null;
        while (!set.Reached && evaluated < Copies)
        {
            var start = evaluated * length / ticks;
            var finish = run.TimeAt(start + length / ticks) + offset;
            if (!ending && now < finish + halfStep) break;
            played ??= ending ? run.Played : run.PlayedSoFar(now);
            if (ending && (played.Count == 0 || played.Max(p => p.OnNs) < finish - halfStep)) break;
            var begins = run.TimeAt(start) + offset;
            var opens = begins - halfStep;
            var keys = played.Where(p => p.OnNs >= opens && p.OnNs < finish + halfStep).ToList();
            evaluated++;
            // The previous pass's final note alone cannot earn a second completed run.
            if (keys.All(k => k.OnNs < begins + halfStep))
            {
                set.MissedPass();
                continue;
            }
            var score = PassageScorer.Score(joined, b => run.TimeAt(start + b), original.BeatTicks, beatNs,
                beatNs * original.Score.Meter.Beats, keys, offsetMs);
            var outcome = new PlayOutcome(PlayMode.InTime, score, null, keys, false, original.Notes[^1].Bar) { Judged = keys };
            Complete(outcome);
        }
    }

    public void Complete(PlayOutcome outcome)
    {
        Last = outcome with { ExercisePasses = ++Completed };
        set.Add(Last);
    }
}
