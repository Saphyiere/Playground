using Microsoft.AspNetCore.Components;
using Prima.Core.Generation;
using Prima.Core.Practice;
using Prima.Core.Routines;
using Prima.UI.Routines;

namespace Prima.UI.Practice;

/// <summary>Only complete performances of the selected exercise belong to a set. Bar loops have their own pass counter.</summary>
public sealed class ExerciseSet(ExerciseRepeat rule, bool joinTonic)
{
    public ExerciseRepeat Rule { get; } = rule;
    public bool JoinTonic { get; } = joinTonic;
    public PlayMode Mode { get; set; }
    public int Attempts { get; private set; }
    public int Progress { get; private set; }
    public bool Reached => Rule.Goal != RepeatGoal.Continuous && Progress >= Rule.Count;
    public string Label => Rule.Goal switch
    {
        RepeatGoal.Consecutive => "Perfect in a row",
        RepeatGoal.Perfect => "Perfect",
        _ => "Full runs",
    };

    public void Reset() => (Attempts, Progress) = (0, 0);

    public void MissedPass()
    {
        if (Rule.Goal == RepeatGoal.Consecutive) Progress = 0;
    }

    public void Add(PlayOutcome how)
    {
        if (Reached || how.Stopped || how.Loop is not null || how.Slipped) return;
        bool perfect;
        if (how.InTime is { Expected: > 0 } timed)
        {
            if (timed.Missed == timed.Expected && how.Played.Count == 0)
            {
                MissedPass();
                return;
            }
            var pass = new PiecePass(timed.Right, timed.Expected, timed.InTimeAccuracy) { Trouble = Trouble.Of(timed.Notes), Extra = timed.Extra };
            perfect = CleanStreak.IsClean(pass, Rule.Timed);
        }
        else if (how.Wait is { Finished: true, Notes: > 0 } waited)
            perfect = !Rule.Timed && waited.RightFirstTime == waited.Notes && waited.WrongKeys == 0 && waited.Apart == 0;
        else return;

        Attempts++;
        if (Rule.Goal is RepeatGoal.Completed or RepeatGoal.Continuous || perfect) Progress++;
        else MissedPass();
    }

    public static bool Supports(PreparedRoutineItem item)
    {
        var recipe = item.Recipe;
        var option = OwnRoutines.OptionOf(item);
        return recipe.Kind switch
        {
            "exercise" => Exercises.Find(option?.TargetId ?? recipe.TargetId)?.Kind == ExerciseKind.Played,
            "drill" => recipe.TargetId is "scales" or "arpeggios" or "independence" || DrillMusicChoice.UsesMusic(option?.TargetId ?? recipe.TargetId, option?.DrillMode),
            "generated" or "excerpt" => item.Guide is null && recipe.TargetId != "rhythm" && item.Mei.Length > 0,
            _ => false,
        };
    }

    public static Exercise? Next(string id)
    {
        if (Exercises.Find(id)?.HanonNumber is int study) return Hanon.All.ElementAtOrDefault(study);
        return ExerciseCatalogue.Main.SkipWhile(e => e.Id != ExerciseCatalogue.Parent(id)).Skip(1)
            .FirstOrDefault(e => e.Kind == ExerciseKind.Played || e.Id is "scales" or "arpeggios" or "intervals");
    }
}

/// <summary>A one-use handoff to the next score in this browser or tablet. A saved preference never starts playback on its own.</summary>
public sealed class ExerciseAdvance(NavigationManager navigation)
{
    private (string Destination, ExerciseRepeat Rule, PlayMode Mode)? pending;

    public void Prepare(string route, ExerciseRepeat rule, PlayMode mode) => pending = (navigation.ToAbsoluteUri(route).AbsoluteUri, rule, mode);

    public (ExerciseRepeat Rule, PlayMode Mode)? Take()
    {
        var next = pending;
        pending = null;
        return next is { } item && item.Destination == navigation.Uri ? (item.Rule, item.Mode) : null;
    }
}
