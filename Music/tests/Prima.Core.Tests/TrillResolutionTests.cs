using Prima.Core.Generation;
using Prima.Core.Music;

namespace Prima.Core.Tests;

public class TrillResolutionTests
{
    [Fact]
    public void OriginalFingerSelectionsRetainTheirStoredSettingsAndMusic()
    {
        var family = ExerciseFamilies.Of("trill-bursts")!;
        Assert.Equal("fingers=2", family.Usual.ToString());
        foreach (var pair in Enumerable.Range(1, 4))
        {
            var previous = $"fingers={pair}";
            var read = family.Read(previous);
            Assert.Equal(previous, read.ToString());
            foreach (var hand in Enum.GetValues<HandUse>())
            {
                var key = new Key(-2, true);
                var original = FamilyMusic.TrillBursts(key, hand, pair);
                var current = family.Music(key, hand, read);
                Assert.Equal(9, current.Bars.Count);
                Assert.Equal(MeiWriter.Write(original), MeiWriter.Write(current));
            }
        }
    }

    [Fact]
    public void TheFourMeasuredNotesResolveOnTheBeatWithTheSelectedPairInEveryKey()
    {
        var exercise = Exercises.Find("trill-bursts")!;
        var family = ExerciseFamilies.Of(exercise.Id)!;
        foreach (var pair in Enumerable.Range(1, 4))
        foreach (var key in Exercises.KeysOf(exercise))
        foreach (var hand in exercise.Hands)
        {
            var stored = $"fingers={pair};pattern=resolve";
            var choice = family.Read(stored);
            Assert.Equal(stored, choice.ToString());
            var score = family.Music(key, hand, choice);
            Assert.Equal(4, score.Bars.Count);
            var written = MeiReader.Read(MeiWriter.Write(score));
            Assert.Equal(score.Expected().Select(n => (n.Id, n.Midi, n.Finger, n.Tick)), written.Expected().Select(n => (n.Id, n.Midi, n.Finger, n.Tick)));
            var loop = score.Performed(Exercises.Round(exercise, score));
            foreach (var staff in written.Expected().GroupBy(n => n.Staff))
            {
                var line = staff.ToList();
                Assert.Equal([0, 2, 4, 3, 2, 1, 0, 1, 0, 1, 0, 1, 0], line.Select(n => key.Spell(n.Midi).Diatonic - key.Spell(line[0].Midi).Diatonic));
                var ornament = line.Where(n => n.Length == Ticks.Sixteenth).ToList();
                Assert.Equal(Enumerable.Range(0, 4).Select(i => (long)Ticks.Quarter * 7 + i * Ticks.Sixteenth), ornament.Select(n => n.Tick));
                var arrival = line.Single(n => n.Bar == 3 && n.Tick == Ticks.Whole * 2);
                Assert.Equal(Ticks.Half, arrival.Length);
                Assert.Equal(line[0].Midi, arrival.Midi);
                Assert.Contains(loop, n => n.WrittenId == arrival.Id);
                var low = staff.Key == 1 ? pair : hand == HandUse.Together ? 6 - pair : pair + 1;
                var high = staff.Key == 1 ? low + 1 : low - 1;
                Assert.Equal([low, high, low, high, low], ornament.Append(arrival).Select(n => n.Finger!.Value));
                Assert.Contains(written.AllMarks, m => m.Kind == MarkKind.Slur && m.StartId == ornament[0].Id && m.EndId == arrival.Id);
            }
        }
    }
}
