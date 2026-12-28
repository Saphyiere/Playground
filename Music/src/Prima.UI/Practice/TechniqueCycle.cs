using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.Core.Scoring;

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
    private IReadOnlyList<ExpectedNote> joined = [];

    // Only the playback timeline is shortened. Keep the original note IDs for engraving, review and evenness.
    public PlayMusic Schedule(double tempo)
    {
        var score = original.Score;
        var bars = score.BarStarts().Where(b => b.Start < length).ToList();
        Bars = bars.Count;
        var last = bars[^1];
        var shortened = last.Bar with { Length = (int)(length - last.Start) };
        score = score with { Bars = [.. score.Bars.Take(Bars - 1), shortened] };
        Copies = original.TimesRound(tempo);
        if (set.Rule.Goal == RepeatGoal.Completed) Copies = Math.Min(Copies, set.Rule.Count - set.Progress);
        joined = [.. original.Notes.Select(n => n.Tick == length ? n with { Length = step } : n)];
        var notes = new List<ExpectedNote>();
        var part = original.PianoPart;
        List<(int Midi, double Beat, double Beats)>? piano = part is null ? null : [];
        for (var i = 0; i < Copies; i++)
        {
            var offset = i * length;
            foreach (var note in i == Copies - 1 ? original.Notes : joined)
            {
                if (i > 0 && note.Tick == 0) continue;
                var id = i == 0 ? note.Id : $"{note.Id}~{i + 1}";
                notes.Add(note with { Id = id, Tick = offset + note.Tick });
            }
            if (part is null) continue;
            foreach (var (midi, beat, beats) in part)
            {
                if (i > 0 && beat == 0) continue;
                var shared = i < Copies - 1 && Math.Round(beat * original.BeatTicks) == length;
                piano!.Add((midi, beat + offset / (double)original.BeatTicks, shared ? step / (double)original.BeatTicks : beats));
            }
        }
        return new PlayMusic(score, notes) { PianoPart = piano, Order = [.. Enumerable.Repeat(Enumerable.Range(0, Bars), Copies).SelectMany(b => b)] };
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
            var expected = evaluated == Copies ? original.Notes : joined;
            var score = PassageScorer.Score(expected, b => run.TimeAt(start + b), original.BeatTicks, beatNs,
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
