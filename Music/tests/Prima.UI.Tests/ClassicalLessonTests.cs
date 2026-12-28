using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.UI.Host;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class ClassicalLessonTests
{
    private static Score Music(string lesson, string target)
    {
        var step = Lessons.All.Single(l => l.StandardKey == lesson).Items.First(i => i.Recipe.TargetId == target);
        return MeiReader.Read(LessonMusic.Prepare(step, new DateOnly(2026, 12, 15)).Mei);
    }

    [Fact]
    public void Changing_hands_in_the_rotation_course_changes_both_the_register_and_returning_finger()
    {
        var right = Music("hanon-focus", "hanon-06").Expected();
        var left = Music("hanon-left-return", "hanon-06").Expected();
        Assert.Equal([48, 57, 55, 57, 53, 57, 52, 57], right.Select(n => n.Midi));
        Assert.Equal(right.Select(n => n.Midi - 12), left.Select(n => n.Midi));
        Assert.All(right.Where(n => n.Midi == 57), n => Assert.Equal((1, 5), (n.Staff, n.Finger)));
        Assert.All(left.Where(n => n.Midi == 45), n => Assert.Equal((2, 1), (n.Staff, n.Finger)));
    }

    [Fact]
    public void The_two_scale_fragments_have_the_same_notes_and_different_final_fingers()
    {
        var finish = Music("hanon-crossings", "hanon-38").Expected();
        var continueUp = Music("hanon-crossings", "hanon-39").Expected();
        Assert.Equal([48, 50, 52, 53, 55, 57, 59, 60], finish.Select(n => n.Midi));
        Assert.Equal(finish.Select(n => n.Midi), continueUp.Select(n => n.Midi));
        Assert.Equal(5, finish[^1].Finger);
        Assert.Equal(1, continueUp[^1].Finger);
    }

    [Fact]
    public void Repeated_notes_change_subdivision_while_the_trill_changes_pitch()
    {
        var three = Music("hanon-repetition", "hanon-44").Expected();
        var four = Music("hanon-repetition", "hanon-47").Expected();
        var trill = Music("hanon-repetition", "hanon-46").Expected();
        Assert.Equal(12, three.Count);
        Assert.Equal(16, four.Count);
        Assert.All(three, n => Assert.Equal((48, Ticks.Quarter / 3), (n.Midi, n.Length)));
        Assert.All(four, n => Assert.Equal((48, Ticks.Quarter / 4), (n.Midi, n.Length)));
        Assert.Equal(Enumerable.Range(0, 16).Select(i => i % 2 == 0 ? 48 : 50), trill.Select(n => n.Midi));
    }

    [Fact]
    public void The_answer_enters_one_bar_later_and_an_octave_lower()
    {
        var notes = Music("bach-imitation", "answer").Expected();
        var upper = notes.Where(n => n.Staff == 1).Take(4);
        var lower = notes.Where(n => n.Staff == 2).Take(4);
        Assert.Equal([60, 62, 64, 67], upper.Select(n => n.Midi));
        Assert.Equal(upper.Select(n => (n.Midi - 12, n.Tick + Ticks.Whole)), lower.Select(n => (n.Midi, n.Tick)));
        Assert.Contains(notes, n => n.Staff == 1 && n.Tick == Ticks.Whole);
    }

    [Fact]
    public void The_grouping_changes_above_steady_quarters()
    {
        var notes = Music("bartok-grouping", "groups").Expected();
        Assert.Equal([0L, 3, 6, 8, 10, 13], notes.Where(n => n.Staff == 1 && n.Midi == 60).Select(n => n.Tick / Ticks.Eighth));
        Assert.Equal(Enumerable.Range(0, 8).Select(i => (long)i * Ticks.Quarter), notes.Where(n => n.Staff == 2).Select(n => n.Tick));
    }

    [Theory]
    [InlineData("czerny-821-1", 1, 120, 76, 79, 77, 79, 76, 77, 74, 76, 72, 84)]
    [InlineData("czerny-599-63", 1, 160, 74, 76, 78, 79, 81, 83, 81, 79, 78, 76, 74, 73)]
    [InlineData("burgmuller-arabesque", 3, 120, 69, 71, 72, 71, 69)]
    public async Task Right_hand_preparation_preserves_the_piece_entrance_and_subdivision(string key, int entry, int subdivision, params int[] pitches)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Directory.Build.props"))) root = root.Parent;
        await using var host = new ComponentHost(new FolderBundle(Path.Combine(root!.FullName, "Music", "library")));
        await host.Store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        await service.RoutinesAsync();
        await host.Store.InstallLessonsAsync(Lessons.All);
        var lesson = (await service.RoutinesAsync(true)).Single(l => l.StandardKey == key);
        var item = lesson.Items.First(i => i.Recipe.Kind == "piece" && i.Recipe.Hands == HandUse.Right);
        Assert.Equal(entry, item.Recipe.FirstBar);
        var day = await service.DayAsync(lesson.Revision);
        var run = await service.BeginExecutionAsync(day!.Id, item.Recipe.Id);
        var notes = MeiReader.Read(run.Item.Mei).Expected();
        Assert.All(notes, n => Assert.Equal(1, n.Staff));
        Assert.Equal(pitches, notes.Take(pitches.Length).Select(n => n.Midi));
        Assert.Equal(Enumerable.Range(0, pitches.Length).Select(i => (long)i * subdivision), notes.Take(pitches.Length).Select(n => n.Tick));
    }
}
