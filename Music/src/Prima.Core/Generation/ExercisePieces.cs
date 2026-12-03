using Prima.Core.Music;

namespace Prima.Core.Generation;

/// <summary>A written exercise as the piece it is: its id and title, the exercise it is, the key it's written in, and what writes its music.</summary>
public sealed record ExercisePiece(string Id, string Title, Exercise Exercise, Key Key, Func<Score> Music)
{
    /// <summary>What it's filed under: the exercise's name, or Hanon's book.</summary>
    public string Work => Exercise.HanonNumber is null ? Exercise.Name : ExercisePieces.HanonWork;

    /// <summary>Who wrote it: Hanon, for his studies; Prima, for its own.</summary>
    public string Composer => Exercise.HanonNumber is null ? ExercisePieces.Composer : ExercisePieces.HanonComposer;
}

/// <summary>
/// The written exercises as the pieces they are. Each is a score file in the library (Music/library/exercises, with its manifest),
/// stored as every piece is, one for each exercise: Hanon's sixty studies as his edition has them, and Prima's own as their music
/// is written in their first key with both hands' parts (a family's at its usual). The Library tool writes the files from here.
/// An exercise is practised on its own screen, which hosts the piece's practice screen (practice mode) with the exercise's own
/// options: its key, Through the keys and a family's variations write its music there, and practice mode plays that as it
/// plays any piece's, with all it has. The catalogue (<see cref="Exercises"/>) keeps the rest: sections, levels, words.
/// </summary>
public static class ExercisePieces
{
    /// <summary>What every exercise piece's id starts with.</summary>
    public const string Prefix = "exercise-";

    /// <summary>Who Prima's own exercises are by, as their pieces say it.</summary>
    public const string Composer = "Prima";

    public const string HanonComposer = "Charles-Louis Hanon";

    public const string HanonWork = "The Virtuoso Pianist";

    /// <summary>Whether a piece is one of the exercises, by its id.</summary>
    public static bool Is(string pieceId) => pieceId.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>The piece an exercise is; null for one that isn't played from music.</summary>
    public static string? IdOf(Exercise exercise) => exercise.Kind == ExerciseKind.Played ? Prefix + exercise.Id : null;

    /// <summary>Every exercise piece, in the catalogue's order, Hanon's studies last.</summary>
    public static IReadOnlyList<ExercisePiece> All => all.Value;

    /// <summary>An exercise piece by its id.</summary>
    public static ExercisePiece? Find(string pieceId) => Is(pieceId) ? byId.Value.GetValueOrDefault(pieceId) : null;

    private static readonly Lazy<IReadOnlyList<ExercisePiece>> all = new(() => [.. Make()]);

    private static readonly Lazy<Dictionary<string, ExercisePiece>> byId = new(() => All.ToDictionary(p => p.Id));

    private static IEnumerable<ExercisePiece> Make()
    {
        foreach (var exercise in Exercises.All.Where(e => e.Kind == ExerciseKind.Played))
        {
            if (exercise.HanonNumber is int number)
            {
                yield return new(IdOf(exercise)!, exercise.Name, exercise, new Key(0), () => WithTempo(Hanon.Printed(number), exercise.Tempo));
                continue;
            }

            var family = ExerciseFamilies.Of(exercise.Id);
            var key = (family is null ? Exercises.KeysOf(exercise) : family.KeysOf(exercise, family.Usual))[0];
            yield return new(IdOf(exercise)!, exercise.Name, exercise, key, () =>
                WithTempo(family is null ? exercise.Music!(key, HandUse.Together) : family.Music(key, HandUse.Together, family.Usual), exercise.Tempo));
        }
    }

    /// <summary>
    /// A score with an exercise's tempo, unprinted, at its first bar, in quarter notes a minute as a score keeps it: so practice
    /// mode opens it at the tempo the exercise starts at, as it opens a piece at its own.
    /// </summary>
    public static Score WithTempo(Score score, double beatsPerMinute)
    {
        if (score.Bars.Count == 0 || score.Bars[0].Tempos.Count > 0) return score;
        var perMinute = beatsPerMinute * score.Meter.BeatTicks / Ticks.Quarter;
        return score with { Bars = [score.Bars[0] with { Tempos = [(0, perMinute)] }, .. score.Bars.Skip(1)] };
    }
}
