using Prima.Core.Music;

namespace Prima.Core.Generation;

/// <summary>
/// A written exercise as one of the pieces it is: its id and title, the exercise it is, which of a family's variations it is
/// (null for one that isn't a family's), whether it's the minor form, its key, and what writes its music.
/// </summary>
public sealed record ExercisePiece(string Id, string Title, Exercise Exercise, FamilyChoice? Form, bool Minor, Key Key, Func<Score> Music)
{
    /// <summary>What it's filed under: the exercise's name, which every form of it shares, or Hanon's book.</summary>
    public string Work => Exercise.HanonNumber is null ? Exercise.Name : ExercisePieces.HanonWork;

    /// <summary>Who wrote it: Hanon, for his studies; Prima, for its own.</summary>
    public string Composer => Exercise.HanonNumber is null ? ExercisePieces.Composer : ExercisePieces.HanonComposer;
}

/// <summary>
/// The written exercises as the pieces they are. Each is a score file in the library (Music/library/exercises, with its manifest),
/// stored and opened as every piece is, so whatever a piece can do an exercise does: a bar tapped to loop, the pen, What's this,
/// another key, When I slip, the review. The Library tool writes the files once from here: Hanon's sixty studies as his edition
/// has them, and Prima's own exercises from their music in their first key with both hands' parts. A family's variations other
/// than its usual one, and the minor form of one played in minor keys, are pieces of their own, all of an exercise's under its
/// name as their work. Its other keys are the piece's Key, as for any piece. The catalogue (<see cref="Exercises"/>) keeps the
/// rest: sections, levels, what each trains and its words.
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

    /// <summary>The piece an exercise opens as: its usual form, in its first key; null for one that isn't played from music.</summary>
    public static string? IdOf(Exercise exercise) => exercise.Kind == ExerciseKind.Played ? Prefix + exercise.Id : null;

    /// <summary>
    /// A form's id: the exercise's, then each of a family's variations set to other than its usual ("-interval-sixth"), then
    /// "-minor" for its minor form.
    /// </summary>
    public static string IdOf(Exercise exercise, FamilyChoice? form, bool minor)
    {
        var family = ExerciseFamilies.Of(exercise.Id);
        var changed = family is null || form is null ? [] : family.Variations.Where(v => form[v.Key] != v.UsualKey).Select(v => $"-{v.Key}-{form[v.Key]}");
        return Prefix + exercise.Id + string.Concat(changed) + (minor ? "-minor" : "");
    }

    /// <summary>Every exercise piece, in the catalogue's order: each played exercise's forms, Hanon's studies last.</summary>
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
                yield return new(IdOf(exercise)!, exercise.Name, exercise, null, false, new Key(0), () => WithTempo(Hanon.Printed(number), exercise.Tempo));
                continue;
            }

            var family = ExerciseFamilies.Of(exercise.Id);
            IEnumerable<FamilyChoice?> forms = family is null ? [null] : [.. family.Every()];
            foreach (var form in forms)
            {
                var keys = family is null || form is null ? Exercises.KeysOf(exercise) : family.KeysOf(exercise, form);
                foreach (var minor in new[] { false, true })
                {
                    if (keys.Where(k => k.Minor == minor).Take(1).ToList() is not [var key]) continue;

                    var named = family is null || form is null || form.Chosen.All(c => family.Variations.First(v => v.Key == c.Key).UsualKey == c.Value)
                        ? exercise.Name : $"{exercise.Name} · {family.Facts(form, HandUse.Together)}";
                    var title = minor ? $"{named} · minor" : named;
                    yield return new(IdOf(exercise, form, minor), title, exercise, form, minor, key, () =>
                        WithTempo(family is not null && form is not null ? family.Music(key, HandUse.Together, form) : exercise.Music!(key, HandUse.Together), exercise.Tempo));
                }
            }
        }
    }

    // The exercise's tempo, unprinted, at its first bar, in quarter notes a minute as a score keeps it: so the piece opens at
    // the tempo the exercise starts at, as a piece opens at its own.
    private static Score WithTempo(Score score, double beatsPerMinute)
    {
        if (score.Bars.Count == 0 || score.Bars[0].Tempos.Count > 0) return score;
        var perMinute = beatsPerMinute * score.Meter.BeatTicks / Ticks.Quarter;
        return score with { Bars = [score.Bars[0] with { Tempos = [(0, perMinute)] }, .. score.Bars.Skip(1)] };
    }
}
