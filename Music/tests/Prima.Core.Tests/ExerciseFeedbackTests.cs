using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Practice;
using Prima.Core.Scoring;

namespace Prima.Core.Tests;

public class ExerciseFeedbackTests
{
    private const long Beat = 1_000_000_000;

    private static PassageResult Play(Score score, int staff, Func<int, int>? velocity = null, Func<int, double>? hold = null,
        IReadOnlyList<(long, long)>? pedal = null, int rollMs = 0)
    {
        var music = MeiReader.Read(MeiWriter.Write(score));
        var notes = music.Expected().Where(n => staff == 0 || n.Staff == staff).ToList();
        var keys = notes.Select((n, i) =>
        {
            var earlier = notes.Count(other => other.Tick == n.Tick && other.Midi < n.Midi);
            var at = n.Tick * Beat / Ticks.Quarter + earlier * rollMs * 1_000_000L;
            return new PlayedNote(n.Midi, at, at + (long)(n.Length * Beat / Ticks.Quarter * (hold?.Invoke(i) ?? 1)), velocity?.Invoke(i) ?? 70);
        }).ToList();
        return PassageScorer.Score(notes, beat => (long)(beat * Beat), Ticks.Quarter, Beat, 4 * Beat, keys, 0, damper: pedal, markings: Markings.Of(music, notes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Dynamic_changes_are_judged_on_the_selected_hand_including_the_final_soft_arrival(int staff)
    {
        var score = ExerciseMusic.SoftToLoud(new Key(0), HandUse.Together);
        int[] levels = [40, 68, 90, 68, 40];
        var perBar = staff == 0 ? 8 : 4;
        var correct = Play(score, staff, i => levels[i / perBar]);
        Assert.Equal(5, correct.Dynamics.Count);
        Assert.All(correct.Dynamics, d => Assert.Equal(Loudness.Right, d.Outcome));
        Assert.Null(RunReviews.ExerciseGoal(correct));

        var missed = Play(score, staff, i => i / perBar == 4 ? 68 : levels[i / perBar]);
        Assert.Equal(Loudness.NoChange, missed.Dynamics[^1].Outcome);
        Assert.Equal(ReviewFocus.Marked, RunReviews.ExerciseGoal(missed)?.Focus);

        var fixedVelocity = Play(score, staff);
        Assert.Empty(fixedVelocity.Dynamics);
        Assert.True(fixedVelocity.UnmeasuredDynamics);
        Assert.Equal(ReviewFocus.Loudness, RunReviews.ExerciseGoal(fixedVelocity)?.Focus);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Swells_distinguish_motion_in_each_direction_from_a_flat_line(int staff)
    {
        var score = ExerciseMusic.Swell(new Key(0), HandUse.Together);
        var good = Play(score, staff, i => 80 - 10 * Math.Abs(4 - i % 8));
        var backwards = Play(score, staff, i => 40 + 10 * Math.Abs(4 - i % 8));
        var flat = Play(score, staff, i => i % 2 == 0 ? 67 : 71);
        Assert.Equal(4, good.Hairpins.Count);
        Assert.All(good.Hairpins, h => Assert.Equal(Swell.Right, h.Outcome));
        Assert.All(backwards.Hairpins, h => Assert.Equal(Swell.WrongWay, h.Outcome));
        Assert.All(flat.Hairpins, h => Assert.Equal(Swell.Flat, h.Outcome));
        Assert.Null(RunReviews.ExerciseGoal(good));
        Assert.Equal(ReviewFocus.Marked, RunReviews.ExerciseGoal(backwards)?.Focus);
        Assert.Equal(ReviewFocus.Marked, RunReviews.ExerciseGoal(flat)?.Focus);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Connecting_the_slur_and_lifting_its_second_note_are_scored_independently(bool walk)
    {
        var score = walk ? FamilyMusic.SlurWalk(new Key(0), HandUse.Together) : ExerciseMusic.TwoNoteSlurs(new Key(0), HandUse.Together);
        var correct = Play(score, 2, hold: i => i % 2 == 1 ? 0.3 : 1);
        Assert.DoesNotContain(correct.Notes, n => n.Touch is not null);
        var gap = Play(score, 2, hold: i => i <= 1 ? 0.3 : 1);
        Assert.Equal(Touch.GapUnderSlur, gap.Notes[0].Touch);
        Assert.Null(gap.Notes[1].Touch);
        Assert.Equal(Touch.StaccatoHeldLong, gap.Notes[3].Touch);
        Assert.Equal(ReviewFocus.Marked, RunReviews.ExerciseGoal(gap)?.Focus);
    }

    [Fact]
    public void Pitch_and_timing_do_not_mask_missing_pedal_slow_chords_or_lost_sustains()
    {
        var chords = ExerciseMusic.PedalChanges(new Key(0), HandUse.Together);
        var missed = Play(chords, 1, pedal: []);
        Assert.Equal(1, missed.InTimeAccuracy);
        Assert.Equal(4, missed.Pedal.Count);
        Assert.All(missed.Pedal, p => Assert.Equal(Pedalling.NotPressed, p.Outcome));
        Assert.Equal(ReviewFocus.Marked, RunReviews.ExerciseGoal(missed)?.Focus);
        var unsupported = Play(chords, 1);
        Assert.True(unsupported.UnmeasuredPedal);
        Assert.NotNull(RunReviews.ExerciseGoal(unsupported));
        var rolled = Play(ExerciseMusic.TriadWalk(new Key(0), HandUse.Together), 1, rollMs: 35);
        Assert.Equal(1, rolled.InTimeAccuracy);
        Assert.Equal(ReviewFocus.Together, RunReviews.ExerciseGoal(rolled)?.Focus);
        var shortHold = Play(ExerciseMusic.HoldAndMove(new Key(0), HandUse.Together), 2, hold: _ => 0.4);
        Assert.Equal(ReviewFocus.Legato, RunReviews.ExerciseGoal(shortHold)?.Focus);
    }

    [Fact]
    public void A_partial_take_is_visible_but_cannot_drive_the_session_tempo_or_claim_unplayed_bars()
    {
        var run = new PieceRun(DateTimeOffset.Now, default, true, 60, "right", 1, true, 2, 2, 3, 2d / 3);
        var session = QuickReview.Session([run], new PieceShape(1, 4, 60));
        Assert.Null(session.NextTempo);
        Assert.Single(session.Rows);
        Assert.True(run.CoversBar(2));
        Assert.False(run.CoversBar(3));
        Assert.False(run.CoversBar(4));
        var loop = run with { From = 2, To = 3, Passes = [new PiecePass(3, 3, 1)] };
        Assert.False(loop.CoversBar(1));
        Assert.True(loop.CoversBar(3));
        Assert.False(loop.CoversBar(4));
    }
}
