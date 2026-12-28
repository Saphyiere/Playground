using Prima.Core.Generation;
using Prima.Core.Music;

namespace Prima.Core.Tests;

public class DrillPassageTests
{
    private static IEnumerable<Notes> Strokes(Score score, int staff) =>
        score.Bars.SelectMany(b => b.Voices.Single(v => v.Staff == staff).Events.OfType<Notes>());

    [Theory]
    [InlineData("intervals")]
    [InlineData("ledger")]
    [InlineData("geography")]
    [InlineData("keys")]
    [InlineData("chords")]
    public void EachScoreIsPlayableAndThePrintedEditionRetainsItsAttacks(string drill)
    {
        foreach (var hand in Enum.GetValues<HandUse>())
        foreach (var fifths in new[] { -7, -2, 0, 3, 7 })
        foreach (var minor in new[] { false, true })
        {
            var options = new DrillPassageOptions(Fifths: fifths, Minor: minor, Hands: hand, Eighths: minor, Step: 4);
            var score = DrillPassages.Generate(drill, options, 41);
            Assert.Equal(new Key(fifths, minor), score.Key);
            Assert.True(score.ShowMeter);
            Assert.Equal(options.Bars, score.Bars.Count);
            foreach (var voice in score.Bars.SelectMany(b => b.Voices))
            {
                var active = voice.Staff == 1 ? hand != HandUse.Left : hand != HandUse.Right;
                Assert.Equal(active, voice.Events.OfType<Notes>().Any());
                var at = 0;
                foreach (var e in voice.Events)
                {
                    Assert.Equal(at, e.Start);
                    at += e.Length;
                }
                Assert.Equal(score.Meter.BarTicks, at);
                foreach (var tone in voice.Events.OfType<Notes>().SelectMany(n => n.Tones))
                    Assert.Equal(score.Key.AlterOf(tone.Pitch.Step), tone.Pitch.Alter);
            }
            var notes = score.Expected();
            Assert.All(notes, n => Assert.InRange(n.Midi, 21, 108));
            Assert.Equal(notes.Count, notes.Select(n => n.Id).Distinct().Count());
            Assert.All(notes.GroupBy(n => n.Tick), attack => Assert.Equal(attack.Count(), attack.Select(n => n.Midi).Distinct().Count()));
            var mei = MeiWriter.Write(score);
            Assert.Equal(mei, MeiWriter.Write(DrillPassages.Generate(drill, options, 41)));
            var read = MeiReader.Read(mei);
            Assert.Equal(score.Key, read.Key);
            Assert.Equal(notes.Select(n => (n.Id, n.Midi, n.Tick, n.Length, n.Staff)), read.Expected().Select(n => (n.Id, n.Midi, n.Tick, n.Length, n.Staff)));
        }
        var variations = Enumerable.Range(0, 12).Select(i => MeiWriter.Write(DrillPassages.Generate(drill, new(), (ulong)i)));
        Assert.True(variations.Distinct().Count() > 1);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void TheRequestedIntervalsHoldEvenAcrossBarsAndNearTheEdgeOfTheRange(bool connected, bool eighths)
    {
        foreach (var range in new[] { 5, 8, 15 })
        foreach (var interval in new[] { 0, 2, 3, 4, 5, 6, 7, 8 }.Where(i => i <= range))
        foreach (var direction in new[] { "up", "down", "alternating", "mixed" })
        {
            var options = new DrillPassageOptions(interval, direction, HandUse.Together, Fifths: -3, Eighths: eighths, Range: range, Connected: connected);
            var score = DrillPassages.Generate("intervals", options, (ulong)(101 * interval + range));
            var beat = eighths ? Ticks.Eighth : Ticks.Quarter;
            foreach (var staff in new[] { 1, 2 })
            {
                var line = Strokes(score, staff).Select(n => n.Tones.Single().Pitch.Diatonic).ToList();
                Assert.InRange(line.Max() - line.Min() + 1, 2, range);
                var moves = new List<int>();
                int? previous = null;
                foreach (var e in score.Bars.SelectMany(b => b.Voices.Single(v => v.Staff == staff).Events))
                {
                    if (e is Rest) { previous = null; continue; }
                    var note = Assert.IsType<Notes>(e);
                    Assert.Equal(beat, note.Length);
                    var position = note.Tones.Single().Pitch.Diatonic;
                    if (previous is { } last) moves.Add(position - last);
                    previous = position;
                }
                Assert.NotEmpty(moves);
                if (!connected) Assert.Equal(line.Count, 2 * moves.Count);
                if (connected && direction is "mixed" or "alternating" && interval != 0)
                    Assert.Equal(score.Meter.BarTicks * options.Bars / beat - 1, moves.Count);
                foreach (var (index, move) in moves.Index())
                {
                    if (interval == 0) Assert.InRange(Math.Abs(move), 1, 7);
                    else Assert.Equal(interval - 1, Math.Abs(move));
                    if (direction == "alternating") Assert.Equal(index % 2 == 0 ? 1 : -1, Math.Sign(move));
                    if (direction is "up" or "down") Assert.Equal(direction == "up" ? 1 : -1, Math.Sign(move));
                }
                if (!connected && interval > 0 && interval < range)
                    Assert.True(line.Chunk(2).Select(pair => pair.Min()).Distinct().Count() > 1);
            }
        }
    }

    [Fact]
    public void LedgerRunsReachTheChosenLineOnEachClefAndSingleCardsRemainSingle()
    {
        foreach (var step in new[] { 1, 2, 3 })
        foreach (var eighths in new[] { false, true })
        {
            var options = new DrillPassageOptions(Direction: "alternating", Hands: HandUse.Together, Step: step, Eighths: eighths);
            var score = DrillPassages.Generate("ledger", options, 33);
            foreach (var bar in score.Bars)
            foreach (var voice in bar.Voices)
            {
                var line = voice.Events.OfType<Notes>().Select(n => n.Tones.Single().Pitch).ToList();
                Assert.Equal(0, PassageGenerator.LedgerLines(line[0], voice.Staff));
                Assert.Equal(step, PassageGenerator.LedgerLines(line[^1], voice.Staff));
                var sign = bar.Number % 2 == 1 ? 1 : -1;
                foreach (var (a, b) in line.Zip(line.Skip(1))) Assert.InRange(sign * (b.Diatonic - a.Diatonic), 1, 2);
            }
            var rng = new Rng(33);
            foreach (var clef in new[] { Clef.Treble, Clef.Bass })
            for (var i = 0; i < 30; i++)
            {
                var card = Drills.Ledger(step, [clef], rng, single: true);
                var note = Assert.Single(card.Score.Expected());
                Assert.Equal(clef == Clef.Treble ? 1 : 2, note.Staff);
                Assert.Equal(note.Midi, Assert.Single(Assert.Single(card.Answer)));
            }
        }
    }

    [Fact]
    public void GeographyHasTimeToMoveAndAConsistentHomeKey()
    {
        for (var step = 1; step <= 4; step++)
        {
            var options = new DrillPassageOptions(Direction: "alternating", Hands: HandUse.Left, Fifths: 3, Step: step);
            var score = DrillPassages.Generate("geography", options, 101);
            var home = Strokes(score, 2).First().Tones.Single().Pitch;
            foreach (var bar in score.Bars)
            {
                var line = bar.Voices.Single(v => v.Staff == 2).Events;
                Assert.IsType<Rest>(line[1]);
                Assert.IsType<Rest>(line[3]);
                Assert.Equal(home, Assert.IsType<Notes>(line[0]).Tones.Single().Pitch);
                var target = Assert.IsType<Notes>(line[2]).Tones.Single().Pitch;
                Assert.InRange((bar.Number % 2 == 1 ? 1 : -1) * (target.Diatonic - home.Diatonic), 2 * step - 1, 2 * step);
            }
        }
    }

    [Fact]
    public void KeyPhrasesStartAndFinishOnTheTonicAndActuallyUseTheSignature()
    {
        foreach (var fifths in Enumerable.Range(-7, 15))
        foreach (var minor in new[] { false, true })
        foreach (var step in Enumerable.Range(1, 6))
        foreach (var bars in new[] { 1, 2, 8 })
        {
            var options = new DrillPassageOptions(Fifths: fifths, Minor: minor, Step: step, Bars: bars, Eighths: bars > 2);
            var score = DrillPassages.Generate("keys", options, (ulong)(bars * step));
            var pitches = Strokes(score, 1).Select(n => n.Tones.Single().Pitch).ToList();
            Assert.Equal(score.Key.TonicStep, pitches[0].Step);
            Assert.Equal(pitches[0], pitches[^1]);
            if (fifths != 0) Assert.Contains(pitches, p => p.Alter != 0);
            Assert.InRange(pitches.Max(p => p.Diatonic) - pitches.Min(p => p.Diatonic), 1, 3 + step);
        }
    }

    [Fact]
    public void FourPartCardsAndChangesHaveCompactHandPositions()
    {
        var rng = new Rng(21);
        foreach (var fifths in Enumerable.Range(-7, 15))
        foreach (var minor in new[] { false, true })
        {
            var options = new DrillPassageOptions(Fifths: fifths, Minor: minor, Step: 4, Hands: HandUse.Together);
            var changes = DrillPassages.Generate("chords", options, rng.Next());
            var cards = Enumerable.Range(0, 40).Select(_ => Drills.RandomChord(4, changes.Key, rng).Score);
            foreach (var score in cards.Append(changes))
            foreach (var attack in score.Expected().GroupBy(n => n.Tick))
            {
                Assert.Equal(4, attack.Count());
                foreach (var staff in new[] { 1, 2 })
                {
                    var tones = attack.Where(n => n.Staff == staff).Select(n => n.Midi).ToArray();
                    Assert.Equal(2, tones.Length);
                    Assert.InRange(tones[1] - tones[0], 1, 9);
                }
            }
            var roots = Strokes(changes, 2).Select(n => n.Tones[0].Pitch.Step).ToArray();
            Assert.Equal(changes.Key.TonicStep, roots[0]);
            Assert.Equal(changes.Key.Degree(4, 3).Step, roots[^2]);
            Assert.Equal(roots[0], roots[^1]);
        }
    }
}
