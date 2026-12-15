using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.Core.Scoring;

namespace Prima.Core.Tests;

public class RcmTechniqueTests
{
    private static List<Notes> NotesOf(Score score, int staff) =>
        [.. score.Bars.SelectMany(b => b.Voices.Where(v => v.Staff == staff).SelectMany(v => v.Events.OfType<Notes>()))];

    [Fact]
    public void SixLevelsHavePlayableRotationsWithSlowerLearningTempos()
    {
        Assert.Equal(["prep-a", "prep-b", "1", "2", "3", "4"], RcmTechnique.Levels.Select(l => l.Key));
        Assert.Equal([4, 5, 5, 5, 5, 6], RcmTechnique.Levels.Select(l => l.Items.Count));
        var activities = RcmTechnique.Levels.SelectMany(l => l.Activities).ToList();
        Assert.Equal(activities.Count, activities.Select(a => a.Id).Distinct().Count());
        foreach (var activity in activities)
        {
            Assert.Same(activity, RcmTechnique.Find(activity.Id));
            var exercise = Exercises.Find(activity.Target);
            Assert.NotNull(exercise);
            Assert.InRange(activity.Recipe.Minutes, 1, 5);
            Assert.InRange(activity.Recipe.Tempo, 20, activity.Rcm - 1);
            Assert.Equal(activity.Keys.Count * (activity.Separately ? 2 : 1), activity.Count);
            for (var i = 0; i < activity.Count; i++)
            {
                var choice = activity.At(i);
                if (activity.Kind == "exercise")
                {
                    Assert.Contains(choice.Key, Exercises.KeysOf(exercise));
                    Assert.Contains(choice.Hands, exercise.Hands);
                }
                else Assert.Contains(activity.Target, (string[])["scales", "arpeggios"]);
                var score = choice.Music();
                var played = score.Expected();
                Assert.NotEmpty(played);
                Assert.All(played, n => Assert.InRange(n.Midi, 21, 108));
                Assert.All(played.GroupBy(n => (n.Midi, n.Tick)), g => Assert.Single(g));
                var read = MeiReader.Read(MeiWriter.Write(score));
                Assert.Equal(played.Select(n => (n.Staff, n.Midi, n.Tick, n.Length)), read.Expected().Select(n => (n.Staff, n.Midi, n.Tick, n.Length)));
            }
        }
        Assert.Null(RcmTechnique.Find("scales"));
    }

    [Fact]
    public void SeparateHandsCycleThroughEachScaleFormInTurn()
    {
        var scales = RcmTechnique.Find("rcm-1-scales")!;
        var turns = Enumerable.Range(0, scales.Count).Select(scales.At).ToList();
        Assert.Equal(18, turns.Select(d => (d.Key, d.Form, d.Hands)).Distinct().Count());
        foreach (var pair in turns.Chunk(2))
        {
            Assert.Equal(pair[0].Key, pair[1].Key);
            Assert.Equal(pair[0].Form, pair[1].Form);
            Assert.Equal([HandUse.Right, HandUse.Left], pair.Select(t => t.Hands));
        }
        var natural = turns.Single(t => t.Key == new Key(0, true) && t.Form == ScaleKind.NaturalMinor && t.Hands == HandUse.Right);
        var harmonic = turns.Single(t => t.Key == new Key(0, true) && t.Form == ScaleKind.HarmonicMinor && t.Hands == HandUse.Right);
        Assert.DoesNotContain(natural.Music().Expected(), n => n.Midi % 12 == 8);
        Assert.Contains(harmonic.Music().Expected(), n => n.Midi % 12 == 8);
        var item = natural.Choice.Item("scales");
        Assert.Equal(2, item.NotesPerBeat);
        Assert.NotEqual(item.Id, (natural.Choice with { PerBeat = 4 }).Item("scales").Id);
        Assert.Equal(Ticks.Eighth, NotesOf(natural.Music(), 1)[0].Length);
    }

    [Theory]
    [InlineData("rcm-prep-a-pentascales", Ticks.Quarter, Articulation.None)]
    [InlineData("rcm-prep-a-detached", Ticks.Quarter, Articulation.Staccato)]
    [InlineData("rcm-prep-b-pentascales", Ticks.Eighth, Articulation.None)]
    [InlineData("rcm-prep-b-detached", Ticks.Eighth, Articulation.Staccato)]
    public void PentascalesReturnToTonicBeforeASingleSolidTriad(string id, int length, Articulation touch)
    {
        var score = RcmTechnique.Find(id)!.At(0).Music();
        foreach (var staff in new[] { 1, 2 })
        {
            var notes = NotesOf(score, staff);
            Assert.Equal(10, notes.Count);
            Assert.All(notes.Take(8), n => Assert.Equal((length, touch), (n.Length, n.Articulation)));
            Assert.Equal(notes[0].Tones.Single().Pitch, notes[8].Tones.Single().Pitch);
            Assert.Equal(new[] { 0, 2, 4 }.Select(i => notes[i].Tones[0].Pitch), notes[9].Tones.Select(t => t.Pitch));
        }
    }

    [Theory]
    [InlineData("rcm-prep-a-broken", 8, true)]
    [InlineData("rcm-prep-b-broken", 8, false)]
    [InlineData("rcm-1-broken", 8, false)]
    [InlineData("rcm-2-broken", 8, false)]
    [InlineData("rcm-3-broken", 14, false)]
    [InlineData("rcm-4-broken", 14, false)]
    public void BrokenTriadsHaveThreeAttacksPerBeatAndTheRightTurn(string id, int beats, bool ascendingOnly)
    {
        var score = RcmTechnique.Find(id)!.At(0).Music();
        var right = NotesOf(score, 1);
        Assert.Equal(beats * 3, right.Count);
        foreach (var group in right.Chunk(3))
        {
            Assert.All(group, n => Assert.Equal(Ticks.Quarter / 3, n.Length));
            Assert.All(group, n => Assert.Equal(new Tuplet(3, 2), n.Tuplet));
            Assert.Same(group[0].Tuplet, group[2].Tuplet);
        }
        var keys = right.Select(n => n.Tones.Single().Pitch.Midi).ToArray();
        if (ascendingOnly) Assert.Equal([60, 62, 64, 65, 67, 69, 71, 72], keys.Where((_, i) => i % 3 == 0));
        else
        {
            Assert.Equal(keys, keys.Reverse());
            Assert.Equal(beats == 8 ? 12 : 24, keys[keys.Length / 2 - 3] - keys[0]);
        }
    }

    [Theory]
    [InlineData("rcm-prep-a-triads", 8, HandUse.Right)]
    [InlineData("rcm-1-solid", 7, HandUse.Right)]
    [InlineData("rcm-3-solid", 13, HandUse.Right)]
    [InlineData("rcm-4-solid", 13, HandUse.Together)]
    public void BlockedChordsHaveFullVoicingsAndRestBetweenShapes(string id, int count, HandUse hands)
    {
        var turn = RcmTechnique.Find(id)!.At(0);
        Assert.Equal(hands, turn.Hands);
        foreach (var staff in new[] { 1, 2 })
        {
            var notes = NotesOf(turn.Music(), staff);
            Assert.Equal(count, notes.Count);
            Assert.All(notes, n => Assert.Equal((3, Ticks.Quarter), (n.Tones.Count, n.Length)));
            Assert.Equal(12 * turn.Activity.Octaves, notes.Max(n => n.Tones[0].Pitch.Midi) - notes[0].Tones[0].Pitch.Midi);
            Assert.All(notes, n => Assert.Equal(0, n.Start % Ticks.Half));
        }
    }

    [Theory]
    [InlineData("rcm-prep-b-contrary", 1)]
    [InlineData("rcm-1-contrary", 2)]
    public void ContraryScalesCrossAtInteriorTonicsAndTurnAtTheFullRange(string id, int octaves)
    {
        var score = RcmTechnique.Find(id)!.At(0).Music();
        var right = NotesOf(score, 1);
        var left = NotesOf(score, 2);
        Assert.Equal(14 * octaves + 1, right.Count);
        Assert.Equal(right.Select(n => n.Tones[0].Finger), left.Select(n => n.Tones[0].Finger));
        Assert.Equal(60 + 12 * octaves, right[7 * octaves].Tones[0].Pitch.Midi);
        Assert.Equal(48 - 12 * octaves, left[7 * octaves].Tones[0].Pitch.Midi);
        Assert.Equal(octaves == 1 ? 5 : 1, right[7].Tones[0].Finger);
    }

    [Theory]
    [InlineData("rcm-2-formula", 0, 60)]
    [InlineData("rcm-2-formula", 1, 55)]
    [InlineData("rcm-3-formula", 0, 62)]
    [InlineData("rcm-4-formula", 0, 60)]
    public void FormulaHasEightLegsAndTheCorrectLeadingTone(string id, int index, int start)
    {
        var turn = RcmTechnique.Find(id)!.At(index);
        Assert.Equal(HandUse.Together, turn.Hands);
        var score = turn.Music();
        var right = NotesOf(score, 1);
        var left = NotesOf(score, 2);
        Assert.Equal(57, right.Count);
        Assert.Equal(57, left.Count);
        Assert.Equal([0, 12, 24, 12, 24, 12, 24, 12, 0], right.Where((_, i) => i % 7 == 0).Select(n => n.Tones[0].Pitch.Midi - start));
        Assert.Equal([0, 12, 0, 12, 24, 12, 0, 12, 0], left.Where((_, i) => i % 7 == 0).Select(n => n.Tones[0].Pitch.Midi - start + 12));
        Assert.All(right.Take(56).Concat(left.Take(56)), n => Assert.Equal(Ticks.Eighth, n.Length));
        Assert.Equal([1, 1, 5, 1, 5, 1, 5, 1, 1], right.Where((_, i) => i % 7 == 0).Select(n => n.Tones[0].Finger!.Value));
        if (id == "rcm-4-formula")
        {
            Assert.Equal([0, 2, 3, 5, 7, 8, 11, 0], right.Take(8).Select(n => n.Tones[0].Pitch.Midi % 12));
            Assert.DoesNotContain(score.Expected(), n => n.Midi % 12 == 10);
        }
    }

    [Fact]
    public void EveryMajorAndMinorTonicIsSelectableAndTrillHandsUseTheirOwnFingers()
    {
        foreach (var group in Technique.Order.GroupBy(k => k.Minor))
            Assert.Equal(Enumerable.Range(0, 12), group.Select(k => k.TonicPitchClass).Order());
        foreach (var step in new[] { 2, 3 })
        {
            var pattern = Technique.FingerPattern(new Key(0), step, HandUse.Together);
            Assert.Equal(step == 2 ? [3, 4] : new[] { 4, 5 }, pattern.Right.Take(2).Select(n => n.Finger));
            Assert.Equal(step == 2 ? [3, 2] : new[] { 2, 1 }, pattern.Left.Take(2).Select(n => n.Finger));
        }
    }
}
