using Prima.Core.Generation;
using Prima.Core.Routines;

namespace Prima.UI.Routines;

/// <summary>
/// What a routine of your own is made of: exercises and drills from the catalogue, each an activity for the minutes it's given,
/// opening its named variation. Unspecified choices like tempo follow the exercise's own settings.
/// </summary>
public static class OwnRoutines
{
    /// <summary>What an exercise is in a routine: "exercise" or "drill", and its id there (a drill's from its address, "scales").</summary>
    public static (string Kind, string Target) Of(Exercise exercise) =>
        exercise.Route is { } route ? ("drill", route[(route.LastIndexOf('/') + 1)..]) : ("exercise", exercise.Id);

    /// <summary>
    /// Whether it can be an activity of a routine: one played, one done away from the keys, or a drill whose screen keeps a
    /// routine's time. A way to practice is to read.
    /// </summary>
    public static bool CanHave(Exercise exercise) => exercise.Kind switch
    {
        ExerciseKind.Played or ExerciseKind.Away => exercise.Route is null,
        ExerciseKind.Drill => ExerciseCatalogue.Option(exercise.Id) is not null,
        _ => false,
    };

    /// <summary>An exercise as an activity: a minute for one away from the keys, three to play, five for a drill.</summary>
    public static PreparedRoutineItem Activity(Exercise exercise) => Activity(exercise, exercise.Kind == ExerciseKind.Away ? 1 : Of(exercise).Kind == "drill" ? 5 : 3);

    public static PreparedRoutineItem Activity(ExerciseOption option, int? minutes = null, string? id = null)
    {
        var entry = option.Entry;
        var prepared = Activity(entry, minutes ?? (entry.Kind switch { ExerciseKind.Away => 1, ExerciseKind.Drill => 5, _ => 3 }), id);
        return prepared with
        {
            OptionId = option.Id,
            Recipe = prepared.Recipe with { Title = option.Label, Step = Math.Max(1, option.Step) },
        };
    }

    /// <summary>An exercise as an activity, for these minutes.</summary>
    public static PreparedRoutineItem Activity(Exercise exercise, int minutes, string? id = null)
    {
        var (kind, target) = Of(exercise);
        return new(new RoutineItem
        {
            Id = id ?? Guid.NewGuid().ToString("N")[..12],
            Kind = kind,
            TargetId = target,
            Title = exercise.Name,
            Purpose = exercise.Does,
            Minutes = minutes,
            Hands = exercise.Hands.Count > 0 ? exercise.Hands[0] : HandUse.Together,
            Mode = "time",
            Tempo = exercise.Tempo,
        }, "", null);
    }

    /// <summary>The exercise an activity is in the catalogue; none for one Claude made from a piece.</summary>
    public static Exercise? ExerciseOf(RoutineItem item) => item.Kind switch
    {
        "exercise" or "study" => Exercises.Find(item.TargetId),
        "echo" => Exercises.Find("playback"),
        "drill" => Exercises.All.FirstOrDefault(e => e.Route == $"drills/{item.TargetId}"),
        _ => null,
    };

    public static ExerciseOption? OptionOf(PreparedRoutineItem prepared)
    {
        var item = prepared.Recipe;
        if (prepared.Guide is not null || item.Kind is not ("exercise" or "drill") || RcmTechnique.Find(item.Id) is not null) return null;
        var id = prepared.OptionId ?? item.TargetId switch
        {
            "geography" => "note-landings",
            "independence" when item.Step is 2 or 3 => $"independence-{item.Step}",
            _ => item.TargetId,
        };
        return ExerciseCatalogue.Option(id);
    }

    public static string NameOf(PreparedRoutineItem prepared)
    {
        var item = prepared.Recipe;
        if (OptionOf(prepared) is { } option) return option.Label;
        return RcmTechnique.Find(item.Id)?.Name ?? ExerciseOf(item)?.Name ?? RoutineWords.American(item.Title);
    }

    /// <summary>Whether a routine has an exercise among its activities.</summary>
    public static bool Matches(PreparedRoutineItem item, string id) => item.Guide is null && RcmTechnique.Find(item.Recipe.Id) is null &&
        (OptionOf(item)?.Id ?? ExerciseOf(item.Recipe)?.Id) == id;

    /// <summary>
    /// Whether an activity is played as you last left it: an exercise or a drill in a routine of your own. One of Claude's is played
    /// as its recipe says (a key, hands, a mode and a tempo), and leaves your own as they were; so is music Claude made from a
    /// piece, wherever it is; and so is an RCM activity, at the player's current place in its rotation.
    /// </summary>
    public static bool AsLeft(RoutineDefinition routine, RoutineItem item) =>
        (routine.Own || routine.BuiltIn) && item.Kind is "exercise" or "drill" && RcmTechnique.Find(item.Id) is null &&
        !routine.Items.Any(i => i.Recipe.Id == item.Id && i.FixedSettings);

    /// <summary>Only the opt-in RCM routines use the technique rotation.</summary>
    public static RcmActivity? Rcm(RoutineDefinition routine, RoutineItem item) => routine.Own || routine.BuiltIn ? RcmTechnique.Find(item.Id) : null;
}
