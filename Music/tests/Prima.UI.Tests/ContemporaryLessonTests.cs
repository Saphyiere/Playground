using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class ContemporaryLessonTests
{
    private static readonly DateOnly Day = new(2026, 12, 15);

    private static Score Model(string target)
    {
        var item = Lessons.All.SelectMany(l => l.Items).First(i => i.Recipe.Kind == "model" && i.Recipe.TargetId == target);
        return MeiReader.Read(LessonMusic.Prepare(item, Day).Mei);
    }

    [Theory]
    [InlineData("ear-answer", 8)]
    [InlineData("rock", 10)]
    [InlineData("jazz", 12)]
    [InlineData("jazz-colors", 10)]
    [InlineData("boogie", 10)]
    [InlineData("soul", 8)]
    [InlineData("game-loop", 8)]
    [InlineData("stride", 10)]
    [InlineData("blues", 12)]
    [InlineData("gospel", 10)]
    [InlineData("funk", 10)]
    [InlineData("film", 10)]
    [InlineData("ragtime", 10)]
    [InlineData("son", 10)]
    [InlineData("bossa", 10)]
    public void ModelsPlayTheSelectedHandsAndCreativeAnswersHaveNoPitchTarget(string key, int minutes)
    {
        var lesson = Lessons.All.Single(l => l.StandardKey == key);
        Assert.Equal(minutes, lesson.Items.Sum(i => i.Recipe.Minutes));
        Assert.Contains(lesson.Items, i => i.Recipe.Kind == "model");
        if (key == "ear-answer") Assert.Equal(["model", "echo", "reflect", "reflect"], lesson.Items.Select(i => i.Recipe.Kind));
        foreach (var item in lesson.Items)
        {
            var step = LessonMusic.Prepare(item, Day);
            if (step.Recipe.Kind == "reflect")
            {
                Assert.Equal("self", step.Recipe.Mode);
                Assert.Empty(step.Mei);
                continue;
            }
            var score = MeiReader.Read(step.Mei);
            Assert.All(score.Bars, b => Assert.All(b.Voices, v => Assert.Equal(Ticks.Whole, v.Events.Sum(e => e.Length))));
            var notes = score.Expected();
            Assert.NotEmpty(notes);
            Assert.All(notes.GroupBy(n => (n.Midi, n.Tick)), attack => Assert.Single(attack));
            if (step.Recipe.Kind != "model") continue;
            Assert.Equal(step.Recipe.Hands != HandUse.Left, notes.Any(n => n.Staff == 1));
            Assert.Equal(step.Recipe.Hands != HandUse.Right, notes.Any(n => n.Staff == 2));
        }
    }

    [Fact]
    public void RockBackbeatsAndBoogieUseDifferentEighthNoteGrids()
    {
        var rock = Model("rock-backbeat").Expected().Where(n => n.Bar == 1).ToList();
        Assert.Equal(Enumerable.Range(0, 8).Select(i => (long)i * Ticks.Eighth), rock.Where(n => n.Staff == 2).Select(n => n.Tick));
        Assert.Equal([480L, 1440], rock.Where(n => n.Staff == 1).Select(n => n.Tick).Distinct());
        var walk = Model("boogie-band").Expected().Where(n => n.Staff == 2).ToList();
        Assert.Equal([36, 40, 43, 45, 46, 45, 43, 40], walk.Take(8).Select(n => n.Midi));
        Assert.Equal([36, 41, 43, 36], walk.Where(n => n.Tick % Ticks.Whole == 0).Select(n => n.Midi));
        Assert.Equal(320L, walk[1].Tick);
    }

    [Fact]
    public void TheNinthsAndSuspensionsResolveOverTheIntendedBass()
    {
        var chords = Model("jazz-ninths").Expected().GroupBy(n => n.Bar).ToList();
        Assert.Equal([50, 43, 48], chords.Select(c => c.Single(n => n.Staff == 2).Midi));
        foreach (var chord in chords)
            Assert.Contains(chord, n => n.Staff == 1 && (n.Midi - chord.Single(t => t.Staff == 2).Midi) % 12 == 2);
        var moving = Model("soul-bass").Expected().Where(n => n.Staff == 1 && n.Midi is 65 or 64 or 70 or 69);
        Assert.Equal([65, 64, 70, 69], moving.Where(n => n.Bar == 1 || n.Midi != 65).Select(n => n.Midi));
    }

    [Fact]
    public void LoopAndStridePatternsKeepTheBassMovingThroughTheChanges()
    {
        var loop = Model("game-theme").Expected();
        Assert.Equal([45, 52, 41, 48, 48, 55, 43, 50], loop.Where(n => n.Staff == 2).Select(n => n.Midi));
        Assert.Equal(32, loop.Count(n => n.Staff == 1));
        var stride = Model("stride-line").Expected().Where(n => n.Staff == 2).GroupBy(n => n.Tick);
        Assert.Equal(Enumerable.Repeat(new[] { 1, 3, 1, 3 }, 4).SelectMany(x => x), stride.Select(group => group.Count()));
    }

    [Fact]
    public void GuideTonesMoveBySemitoneOverThreeRootsAndTheAnswerIsOffTheBeat()
    {
        var notes = Model("jazz-comp").Expected();
        Assert.Equal([50, 43, 48], notes.Where(n => n.Staff == 2).Select(n => n.Midi));
        Assert.Equal([65, 72, 65, 71, 64, 71], notes.Where(n => n.Staff == 1 && n.Tick % Ticks.Whole == 0).Select(n => n.Midi));
        Assert.Equal(6, notes.Count(n => n.Staff == 1 && n.Tick % Ticks.Whole == 3 * Ticks.Eighth));
    }

    [Fact]
    public void ShuffleAndTurnaroundAreDifferentFromTheSustainedEnding()
    {
        var shuffle = Model("blues-shuffle").Expected();
        Assert.Equal([0L, 320, 480, 800, 960, 1280, 1440, 1760], shuffle.Take(8).Select(n => n.Tick));
        var repeat = Model("blues-turn").Expected();
        Assert.Equal([48, 48, 48, 48, 41, 41, 48, 48, 43, 41, 48, 43], repeat.Where(n => n.Staff == 2 && n.Tick % Ticks.Whole == 0).Select(n => n.Midi));
        var end = Model("blues-end").Expected().Where(n => n.Bar == 12);
        Assert.Equal([48, 64, 70], end.Select(n => n.Midi).Order());
        Assert.All(end, n => Assert.Equal(Ticks.Whole, n.Length));
    }

    [Fact]
    public void RagtimeTieLeavesBeatThreeToTheBass()
    {
        var notes = Model("rag-tune").Expected();
        Assert.Equal(Ticks.Quarter, notes.Single(n => n.Tick == 3 * Ticks.Eighth && n.Staff == 1).Length);
        Assert.DoesNotContain(notes, n => n.Staff == 1 && n.Tick % Ticks.Whole == Ticks.Half);
        Assert.Equal(2, notes.Count(n => n.Staff == 2 && n.Tick % Ticks.Whole == Ticks.Half));
    }

    [Fact]
    public void SonClaveContinuesAcrossTheGapAndBossaUsesItsOwnBass()
    {
        var cycle = Model("son-return").Expected();
        var bass = cycle.Where(n => n.Staff == 2).Select(n => n.Tick / Ticks.Eighth).ToArray();
        Assert.Equal([0L, 3, 6, 10, 12, 16, 19, 22, 26, 28, 32, 35, 38, 42, 44], bass);
        Assert.DoesNotContain(cycle, n => n.Staff == 1 && n.Bar is 3 or 4);
        Assert.Equal(33L * Ticks.Eighth, cycle.First(n => n.Staff == 1 && n.Bar == 5).Tick);
        var bossa = Model("bossa-together").Expected().Where(n => n.Staff == 2);
        Assert.Equal([48, 43, 48, 43, 41, 48, 41, 48], bossa.Select(n => n.Midi));
        Assert.All(bossa, n => Assert.Equal(0, n.Tick % Ticks.Half));
    }
}
