using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Scoring;

namespace Prima.Core.Tests;

public class ExerciseTargetTests
{
    [Theory]
    [InlineData(-2, false, "2124124", "2142142")]
    [InlineData(-5, true, "2312312", "3213212")]
    [InlineData(6, false, "1231235", "5321321")]
    [InlineData(-6, true, "1231235", "5421421")]
    public void Arpeggios_use_a_crossing_group_inside_each_octave(int fifths, bool minor, string right, string left)
    {
        var item = Technique.Arpeggio(new Key(fifths, minor), 2, HandUse.Together);
        foreach (var (hand, pattern) in new[] { (item.Right, right), (item.Left, left) })
        {
            Assert.Equal(pattern + string.Concat(pattern.Reverse().Skip(1)), string.Concat(hand.Select(n => n.Finger)));
            Assert.Contains(hand, n => n.CrossingNext);
        }
    }

    [Fact]
    public void Arpeggios_never_repeat_a_finger_across_a_change_of_pitch_including_grouped_returns()
    {
        foreach (var key in Technique.Order)
        foreach (var octaves in Enumerable.Range(1, 4))
        {
            var item = Technique.Arpeggio(key, octaves, HandUse.Together);
            foreach (var hand in new[] { item.Right, item.Left })
            foreach (var (a, b) in hand.Zip(hand.Skip(1)))
                Assert.NotEqual(a.Finger, b.Finger);

            if (octaves is not (2 or 4)) continue;
            foreach (var count in new[] { 3, 4 })
            {
                var grouped = FamilyMusic.GroupedArpeggio(key, HandUse.Together, count, octaves);
                var score = MeiReader.Read(MeiWriter.Write(grouped));
                foreach (var staff in new[] { 1, 2 })
                {
                    var fingers = (staff == 1 ? item.Right : item.Left).Select(n => n.Finger).ToList();
                    Assert.Equal(fingers.Concat(fingers.Skip(1)), score.Expected().Where(n => n.Staff == staff).Select(n => n.Finger!.Value));
                }
            }
        }
    }

    [Fact]
    public void Both_hands_have_separate_home_keys_for_widening_jumps()
    {
        foreach (var key in Technique.Order)
        {
            var score = ExerciseMusic.JumpLadder(key, HandUse.Together);
            foreach (var pair in score.Expected().GroupBy(n => n.Tick))
            {
                var right = pair.Single(n => n.Staff == 1);
                var left = pair.Single(n => n.Staff == 2);
                Assert.InRange(left.Midi, 21, right.Midi - 1);
            }
        }
    }

    [Fact]
    public void Geography_includes_both_selected_distances_and_obeys_the_chosen_direction()
    {
        foreach (var step in Enumerable.Range(1, 4))
        foreach (var direction in new[] { "up", "down", "alternating", "mixed" })
        for (ulong seed = 0; seed < 32; seed++)
        {
            var options = new DrillPassageOptions(Step: step, Direction: direction, Bars: 2);
            var music = DrillPassages.Generate("geography", options, seed);
            var moves = music.Expected().Chunk(2).Select(pair => music.Key.Spell(pair[1].Midi).Diatonic - music.Key.Spell(pair[0].Midi).Diatonic).ToList();
            Assert.Equal([step * 2 - 1, step * 2], moves.Select(Math.Abs).Order());
            if (direction == "up") Assert.All(moves, m => Assert.True(m > 0));
            if (direction == "down") Assert.All(moves, m => Assert.True(m < 0));
            if (direction is "mixed" or "alternating") Assert.True(moves[0] * moves[1] < 0);
        }
    }

    [Fact]
    public void Short_chord_reading_varies_the_ending_and_keeps_the_shapes_in_key()
    {
        foreach (var key in Technique.Order)
        {
            var options = new DrillPassageOptions(Step: 2, Bars: 2, Fifths: key.Fifths, Minor: key.Minor);
            var sequences = new HashSet<string>();
            var endings = new HashSet<int>();
            for (ulong seed = 0; seed < 128; seed++)
            {
                var score = DrillPassages.Generate("chords", options, seed);
                var triads = score.Expected().GroupBy(n => n.Tick).ToList();
                Assert.Equal(4, triads.Count);
                var roots = triads.Select(group => group.Min(n => n.Midi) % 12).ToArray();
                Assert.Equal(key.TonicPitchClass, roots[0]);
                Assert.All(roots.Zip(roots.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
                Assert.All(triads, group =>
                {
                    Assert.Equal(3, group.Count());
                    Assert.Equal(7, group.Max(n => n.Midi) - group.Min(n => n.Midi));
                });
                sequences.Add(string.Join(',', roots));
                endings.Add(roots[^1]);
            }
            Assert.True(sequences.Count >= 10);
            Assert.Contains(key.TonicPitchClass, endings);
            Assert.Contains(key.Degree(4, 4).Midi % 12, endings);
        }
    }

    [Fact]
    public void Fixed_jumps_land_at_the_selected_distance_on_either_staff()
    {
        foreach (var size in Enumerable.Range(2, 8))
        foreach (var key in Technique.Order)
        {
            var options = new DrillPassageOptions(Hands: HandUse.Together, Fifths: key.Fifths, Minor: key.Minor,
                Direction: "down", Step: size / 2, Jump: size, Eighths: true);
            var music = DrillPassages.Generate("geography", options, 0);
            foreach (var staff in music.Expected().GroupBy(n => n.Staff))
            foreach (var pair in staff.Chunk(2))
            {
                Assert.Equal(key.TonicPitchClass, pair[0].Midi % 12);
                Assert.Equal(size - 1, key.Spell(pair[0].Midi).Diatonic - key.Spell(pair[1].Midi).Diatonic);
            }
        }
    }

    [Fact]
    public void A_tonic_can_be_identified_in_any_octave_but_a_written_note_needs_its_register()
    {
        foreach (var key in Technique.Order)
        {
            var target = Assert.Single(Assert.Single(Drills.KeySignature(key).Answer));
            foreach (var pitch in Enumerable.Range(21, 88))
            {
                PlayedNote[] played = [new(pitch, 100, 200, 65)];
                var tonic = DrillScorer.Note(target, played, 0, anyOctave: true)!;
                Assert.Equal(key.TonicPitchClass == pitch % 12, tonic.Right);
                Assert.False(tonic.OctaveOff);
                var note = DrillScorer.Note(target, played, 0)!;
                Assert.Equal(pitch == target, note.Right);
                Assert.Equal(tonic.Right && !note.Right, note.OctaveOff);
            }
        }
    }

    [Fact]
    public void Solo_left_practice_keeps_its_chords_and_selected_fingers_without_losing_the_upper_part()
    {
        foreach (var key in Technique.Order)
        {
            List<Func<Key, HandUse, Score>> exercises = [ExerciseMusic.Cadence, ExerciseMusic.CadenceFar];
            if (!key.Minor) exercises.Add(ExerciseMusic.FourChords);
            foreach (var pair in Enumerable.Range(1, 4))
            {
                exercises.Add((k, hand) => FamilyMusic.SlurWalk(k, hand, pair));
                exercises.Add((k, hand) => FamilyMusic.TrillBursts(k, hand, pair));
                exercises.Add((k, hand) => FamilyMusic.TrillBursts(k, hand, pair, resolve: true));
            }
            foreach (var generate in exercises)
            {
                var full = generate(key, HandUse.Together);
                var left = generate(key, HandUse.Left);
                var combined = ExerciseMusic.PracticeParts(full, left);
                var saved = MeiReader.Read(MeiWriter.Write(combined));
                Assert.Equal(full.Marks.Count, saved.AllMarks.Count());
                foreach (var staff in new[] { 1, 2 })
                {
                    var expected = (staff == 2 ? left : full).Expected().Where(n => n.Staff == staff);
                    var actual = saved.Expected().Where(n => n.Staff == staff);
                    Assert.Equal(expected.Select(n => (n.Id, n.Tick, n.Midi, n.Finger, n.Slur)), actual.Select(n => (n.Id, n.Tick, n.Midi, n.Finger, n.Slur)));
                }
            }
        }
    }

    [Fact]
    public void Pedal_changes_offer_four_pedalled_triads_to_each_selected_hand()
    {
        foreach (var key in Technique.Order)
        {
            var score = MeiReader.Read(MeiWriter.Write(ExerciseMusic.PedalChanges(key, HandUse.Together)));
            var all = score.Expected();
            Assert.Equal(4, Markings.Of(score, all).Pedal.Count);
            foreach (var staff in new[] { 1, 2 })
            {
                var selected = all.Where(n => n.Staff == staff).ToList();
                Assert.Equal(12, selected.Count);
                Assert.Equal(4, Markings.Of(score, selected).Pedal.Count);
            }
        }
    }
}
