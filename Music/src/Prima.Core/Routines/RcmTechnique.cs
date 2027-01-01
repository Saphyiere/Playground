using Prima.Core.Generation;
using Prima.Core.Music;

namespace Prima.Core.Routines;

/// <summary>
/// Adapted technical practice based on the Royal Conservatory Piano Syllabus, 2022 edition, pp. 9–38 and examples
/// on pp. 120–121. The numbers are quarter-note beats per minute. The learning tempo is Prima's suggestion.
/// </summary>
public static class RcmTechnique
{
    private static readonly Key C = new(0), G = new(1), D = new(2), A = new(3), F = new(-1), Bb = new(-2), Eb = new(-3);
    private static readonly Key Am = new(0, true), Em = new(1, true), Bm = new(2, true), Dm = new(-1, true), Gm = new(-2, true), Cm = new(-3, true);

    public static IReadOnlyList<RcmLevel> Levels { get; } =
    [
        new("prep-a", "Preparatory A", 9, [
            .. Pentascales("prep-a", Keys(C, G, D, Am), 1, 100),
            new("rcm-prep-a-broken", "prep-a", "Ascending triad sequence, broken", "exercise", "triad-walk", Keys(C), true, 1, 3, 60),
            new("rcm-prep-a-triads", "prep-a", "Ascending triad sequence, solid", "exercise", "triad-walk", Keys(C), true, 1, 0, 72),
        ]),
        new("prep-b", "Preparatory B", 14, [
            .. Pentascales("prep-b", Keys(D, A, F, Em, Dm), 2, 60),
            Scales("prep-b", Keys(C, G, Am), true, 1, 60),
            Contrary("prep-b", 1, 60),
            .. Triads("prep-b", Keys(C, G, Am), true, 1, 50),
        ]),
        new("1", "Level 1", 19, [
            Scales("1", [.. Keys(C, G, F), .. Forms([Am, Em, Dm], ScaleKind.NaturalMinor, ScaleKind.HarmonicMinor)], true, 2, 69),
            Contrary("1", 2, 69),
            Chromatic("1", C, 69),
            .. Triads("1", Keys(C, G, F, Am, Em, Dm), true, 1, 50, 100),
        ]),
        new("2", "Level 2", 25, [
            Scales("2", [.. Keys(G, F, Bb), .. Forms([Em, Dm, Gm], ScaleKind.HarmonicMinor, ScaleKind.MelodicMinor)], true, 2, 80),
            Formula("2", Keys(C, G), 80),
            Chromatic("2", G, 80),
            .. Triads("2", Keys(G, F, Bb, Em, Dm, Gm), true, 1, 60, 112),
        ]),
        new("3", "Level 3", 31, [
            Scales("3", [.. Keys(D, F, Bb), .. Forms([Bm, Dm, Gm], ScaleKind.HarmonicMinor, ScaleKind.MelodicMinor)], false, 2, 80),
            Formula("3", Keys(D), 80),
            Chromatic("3", D, 80),
            .. Triads("3", Keys(D, F, Bb, Bm, Dm, Gm), true, 2, 69, 120),
        ]),
        new("4", "Level 4", 38, [
            Scales("4", [.. Keys(D, A, Bb, Eb), .. Forms([Bm, Gm, Cm], ScaleKind.HarmonicMinor, ScaleKind.MelodicMinor)], false, 2, 92),
            Formula("4", [(Cm, ScaleKind.HarmonicMinor)], 92),
            Chromatic("4", C, 104),
            .. Triads("4", Keys(D, A, Bb, Eb, Bm, Gm, Cm), false, 2, 60, 120),
            new("rcm-4-arpeggios", "4", "Arpeggios, two octaves", "drill", "arpeggios", Keys(D, A, Bb, Eb, Bm, Gm, Cm), true, 2, 2, 72, 3),
        ]),
    ];

    public static RcmLevel? Level(string key) => Levels.FirstOrDefault(l => l.Key == key);

    public static RcmActivity? Find(string id) => id.StartsWith("rcm-", StringComparison.Ordinal) ? Levels.SelectMany(l => l.Activities).FirstOrDefault(a => a.Id == id) : null;

    private static RcmActivity[] Pentascales(string level, IReadOnlyList<(Key, ScaleKind)> keys, int perBeat, int tempo) =>
    [
        new($"rcm-{level}-pentascales", level, "Pentascales, legato", "exercise", "five-chord", keys, true, 0, perBeat, tempo),
        new($"rcm-{level}-detached", level, "Pentascales, staccato", "exercise", "detached", keys, true, 0, perBeat, tempo),
    ];

    private static RcmActivity Scales(string level, IReadOnlyList<(Key, ScaleKind)> keys, bool separately, int octaves, int tempo) =>
        new($"rcm-{level}-scales", level, $"Scales, {Extent(octaves)}", "drill", "scales", keys, separately, octaves, 2, tempo, 3);

    private static RcmActivity Contrary(string level, int octaves, int tempo) =>
        new($"rcm-{level}-contrary", level, $"Contrary motion, {Extent(octaves)}", "exercise", "contrary", Keys(C), false, octaves, 2, tempo);

    private static RcmActivity Chromatic(string level, Key start, int tempo) =>
        new($"rcm-{level}-chromatic", level, "Chromatic scale", "exercise", "chromatic", Keys(start), true, 1, 2, tempo);

    private static RcmActivity Formula(string level, IReadOnlyList<(Key, ScaleKind)> keys, int tempo) =>
        new($"rcm-{level}-formula", level, "Two-octave formula pattern", "exercise", "scale-parting", keys, false, 2, 2, tempo);

    private static IEnumerable<RcmActivity> Triads(string level, IReadOnlyList<(Key, ScaleKind)> keys, bool separately, int octaves, int broken, int? solid = null)
    {
        yield return new($"rcm-{level}-broken", level, $"Broken tonic triads, {Extent(octaves)}", "exercise", "broken-inversions", keys, separately, octaves, 3, broken);
        if (solid.HasValue) yield return new($"rcm-{level}-solid", level, $"Solid tonic triads, {Extent(octaves)}", "exercise", "inversions", keys, separately, octaves, 0, solid.Value);
    }

    private static string Extent(int octaves) => octaves == 1 ? "one octave" : "two octaves";

    private static (Key, ScaleKind)[] Keys(params Key[] keys) => [.. keys.Select(k => (k, k.Minor ? ScaleKind.NaturalMinor : ScaleKind.Major))];

    private static IEnumerable<(Key, ScaleKind)> Forms(Key[] keys, ScaleKind first, ScaleKind second) => keys.SelectMany(k => new[] { (k, first), (k, second) });
}

public sealed record RcmLevel(string Key, string Name, int Page, IReadOnlyList<RcmActivity> Activities)
{
    public string Title => $"RCM {Name} technique";

    public string Summary =>
        $"Adapted technical practice from the 2022 RCM piano syllabus, page {Page}. Each activity rotates separately after a complete run. " +
        "Choose a key and hand or repeat the last one. Start slowly and use the RCM tempo as a reference. Exam preparation also includes musicianship and repertoire.";

    public IReadOnlyList<PreparedRoutineItem> Items => [.. Activities.Select(a => new PreparedRoutineItem(a.Recipe, "", null))];
}

/// <summary>PerBeat is zero for quarter-note chords followed by quarter rests.</summary>
public sealed record RcmActivity(string Id, string Level, string Name, string Kind, string Target, IReadOnlyList<(Key Key, ScaleKind Form)> Keys,
    bool Separately, int Octaves, int PerBeat, double Rcm, int Minutes = 2)
{
    public string LevelName => RcmTechnique.Level(Level)?.Name ?? Level;

    public double Tempo => Math.Min(72, Math.Round(Rcm * 0.7));

    public string Note => PerBeat switch { 1 => "in quarters", 2 => "in eighths", 3 => "in triplets", _ => "with a beat of rest between chords" };

    public int Count => Keys.Count * (Separately ? 2 : 1);

    public RcmToday At(int index)
    {
        index = Math.Clamp(index, 0, Count - 1);
        var (key, form) = Keys[Separately ? index / 2 : index];
        var hands = !Separately ? HandUse.Together : index % 2 == 0 ? HandUse.Right : HandUse.Left;
        return new(this, index, key, form, hands);
    }

    public RoutineItem Recipe => new()
    {
        Id = Id,
        Kind = Kind,
        TargetId = Target,
        Title = Name,
        Purpose = Focus,
        Minutes = Minutes,
        Hands = At(0).Hands,
        Mode = "time",
        Tempo = Tempo,
        Fifths = Keys[0].Key.Fifths,
        Minor = Keys[0].Key.Minor,
        Step = 1,
    };

    public string Focus => Target switch
    {
        "five-chord" => "Join the five notes up and back. Hold the returning home note, then land all three chord tones at once.",
        "detached" => "Keep each note short and light. Return to the home note and finish with one solid chord.",
        "triad-walk" when PerBeat == 3 => "Move up one scale step per beat. Play three even notes on each beat, finishing with the high tonic triad.",
        "triad-walk" => "Play one chord and rest for a beat. Move up a scale step in each rest, stopping at the high tonic triad.",
        "contrary" => "Start an octave apart. Move away from each other, turn together and come back without a pause.",
        "chromatic" => "Play every key in order for an octave and return. Listen for an even pulse across pairs of white keys.",
        "scale-parting" => "Climb one octave together, move apart and back, then climb the next octave. Reverse the route on the way down.",
        "broken-inversions" => "Play one inversion per beat in even threes. Repeat the top note as you reverse the highest chord to come down.",
        "inversions" => "Play each inversion as one chord. Release and move during the rest. Return through the same shapes.",
        "arpeggios" => "Hear the home note, third and fifth before playing. Keep their spacing even through the turn and back.",
        _ => "Connect the steps going up and down. Listen for a steady pulse across the thumb crossings.",
    };
}

/// <summary>The selected turn in one activity's rotation, fixed while the music is on the stand.</summary>
public sealed record RcmToday(RcmActivity Activity, int Index, Key Key, ScaleKind Form, HandUse Hands)
{
    public string Played
    {
        get
        {
            var key = Activity.Target == "chromatic" ? $"From {Key.Name.Split(' ')[0]}" : Key.Name;
            var form = Activity.Target is "scales" or "scale-parting" && Key.Minor ? Form switch
            {
                ScaleKind.HarmonicMinor => ", harmonic",
                ScaleKind.MelodicMinor => ", melodic",
                _ => ", natural",
            } : "";
            return $"{key}{form}, {(Hands switch { HandUse.Right => "right hand", HandUse.Left => "left hand", _ => "both hands" })}";
        }
    }

    public TechniqueChoice Choice => new(Key, Activity.Target == "arpeggios" ? ScaleKind.Arpeggio : Form, Activity.Octaves, Hands, 1) { PerBeat = Activity.PerBeat };

    /// <summary>Write both parts for the exercise player. Its hand control chooses which part to play.</summary>
    public Score Music() => Activity.Target switch
    {
        "five-chord" or "detached" => FamilyMusic.Pentascale(Key, HandUse.Together, Activity.PerBeat, Activity.Target == "detached" ? Articulation.Staccato : Articulation.None),
        "triad-walk" or "broken-inversions" or "inversions" => FamilyMusic.TriadStudy(Key, HandUse.Together, Activity.Octaves, Activity.Target == "triad-walk", Activity.PerBeat == 3),
        "scale-parting" => FamilyMusic.PartingScale(Key, HandUse.Together, adjacent: true),
        "contrary" => ExerciseMusic.ContraryScale(Key, HandUse.Together, Activity.Octaves),
        "chromatic" => ExerciseMusic.Chromatic(Key, HandUse.Together),
        _ => Choice.Item(Activity.Target).Score,
    };
}
