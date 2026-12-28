namespace Prima.Core.Generation;

/// <summary>A named way of playing a catalogue exercise. TargetId keeps the original score, route and history identity.</summary>
public sealed record ExerciseOption(string Id, string TargetId, string Name, string? Variation = null, int Step = 0)
{
    public string? DrillMode { get; init; }
    public Exercise Entry => Exercises.Find(TargetId)!;
    public string Label => ExerciseCatalogue.Options(Id).Count > 1 ? $"{ExerciseCatalogue.Name(Id)} · {Name}" : ExerciseCatalogue.Name(Id);
}

/// <summary>The choices the player browses. Exercises.All remains the registry of playable sources and historical IDs.</summary>
public static class ExerciseCatalogue
{
    private sealed record Group(string Id, string Name, params ExerciseOption[] Options);

    private static readonly Group[] Groups =
    [
        new("notes", "Note reading",
            new("notes", "notes", "Spaced review"),
            new("endless", "endless", "Endless notes"),
            new("ledger-notes", "ledger", "Ledger notes") { DrillMode = "questions" },
            new("ledger", "ledger", "Ledger lines") { DrillMode = "music" },
            new("note-landings", "geography", "Find by touch") { DrillMode = "questions" }),
        new("intervals", "Intervals"),
        new("chords", "Chord reading",
            new("chords", "chords", "Single chords") { DrillMode = "questions" },
            new("chord-changes", "chords", "Chord changes") { DrillMode = "music" },
            new("triad-walk", "triad-walk", "Up the scale")),
        new("keys", "Key signatures",
            new("keys", "keys", "Find the tonic") { DrillMode = "questions" },
            new("key-phrase", "keys", "Play a phrase") { DrillMode = "music" }),
        new("rhythm", "Rhythm"),
        new("geography", "Keyboard geography",
            new("geography", "geography", "Timed jumps") { DrillMode = "music" },
            new("jump-ladder", "jump-ladder", "Increasing distance"),
            new("octave-jump", "octave-jump", "Octave jumps"),
            new("chord-jump", "chord-jump", "Chord jumps")),
        new("playback", "Listen and play back"),
        new("five", "Five fingers",
            new("five", "five", "Even"),
            new("major-minor", "major-minor", "Major then minor"),
            new("mirror", "mirror", "Mirror"),
            new("long-short", "long-short", "Long–short", "rhythm=long"),
            new("short-long", "long-short", "Short–long", "rhythm=short"),
            new("detached", "detached", "Detached"),
            new("five-chord", "five-chord", "Chord ending"),
            new("independence", "independence", "Measured evenness", Step: 1)),
        new("scales", "Scales",
            new("scales", "scales", "Parallel"),
            new("contrary", "contrary", "Contrary motion"),
            new("scale-parting", "scale-parting", "Parting and returning"),
            new("chromatic", "chromatic", "Chromatic")),
        new("thumb-three", "Thumb crossings"),
        new("arpeggios", "Arpeggios",
            new("arpeggios", "arpeggios", "Continuous"),
            new("arpeggio-groups", "arpeggio-groups", "Accent groups")),
        new("passed", "Passing a chord between hands"),
        new("inversions", "Inversions",
            new("inversions", "inversions", "Blocked"),
            new("broken-inversions", "broken-inversions", "Broken")),
        new("chord-kinds", "Chord quality"),
        new("cadence", "Cadences",
            new("cadence", "cadence", "Close positions"),
            new("cadence-far", "cadence-far", "Travelling")),
        new("four-chords", "Four-chord loop"),
        new("alberti", "Alberti bass"),
        new("waltz", "Waltz bass"),
        new("trill-2-3", "Finger alternation",
            new("trill-2-3", "trill-2-3", "Fingers 2 and 3", "pair=2"),
            new("trill-1-2", "trill-2-3", "Fingers 1 and 2", "pair=1"),
            new("trill-1-3", "trill-1-3", "Alternating thirds"),
            new("doorknob", "doorknob", "Thumb to fifth finger"),
            new("small-turns", "small-turns", "Changing pairs"),
            new("independence-2", "independence", "Evenness · inner pair", Step: 2),
            new("independence-3", "independence", "Evenness · outer pair", Step: 3)),
        new("trill-bursts", "Trill endings",
            new("trill-bursts", "trill-bursts", "Up the scale", "pattern="),
            new("trill-resolve", "trill-bursts", "Resolve to tonic", "pattern=resolve")),
        new("hold-one", "Holding one finger",
            new("hold-one", "hold-one", "Four fingers move"),
            new("hold-turn", "hold-turn", "Repeat a neighbour")),
        new("hold-move", "Hold one hand and move the other"),
        new("two-to-one", "Two against one"),
        new("smooth-detached", "Contrasting touches"),
        new("two-three", "Two against three"),
        new("slurs", "Two-note slurs",
            new("slurs", "slurs", "In position"),
            new("slur-walk", "slur-walk", "Up the scale")),
        new("soft-loud", "Dynamics",
            new("soft-loud", "soft-loud", "Stepped levels"),
            new("swell", "swell", "Growing and fading")),
        new("pedal-changes", "Pedal changes"),
        new("thirds", "Moving thirds"),
        new("bounce", "Repeated double notes"),
        new("octave-scale", "Octave scale"),
    ];

    private static readonly Group[] Guides =
    [
        new("bench", "At the piano", new("bench", "bench", "Bench height"), new("balance", "balance", "Balance"), new("hand-shape", "hand-shape", "Hand shape")),
        new("tension-check", "Reset between attempts", new("tension-check", "tension-check", "Tension check"), new("shoulders", "shoulders", "Shoulders"),
            new("swings", "swings", "Arm swings"), new("wrists", "wrists", "Wrist turns"), new("shake", "shake", "Shake out"), new("stretches", "stretches", "Rest"), new("stop", "stop", "When to stop")),
        new("arm-drop", "Touch preparation", new("arm-drop", "arm-drop", "Supported release"), new("drop", "drop", "One note"), new("wrist-circles", "wrist-circles", "Wrist circles")),
        new("slow", "Tempo and hands", new("slow", "slow", "Starting speed"), new("hands-apart", "hands-apart", "Separate hands"), new("ladder", "ladder", "Tempo ladder")),
        new("small-bits", "Passage repair", new("small-bits", "small-bits", "Small sections"), new("fix-now", "fix-now", "Repair a spot")),
        new("mix", "Spacing and order", new("mix", "mix", "Alternate tasks"), new("sleep", "sleep", "Spacing"), new("hard-first", "hard-first", "Order")),
        new("record", "Review a take", new("record", "record", "Listen back"), new("side-video", "side-video", "Side view")),
    ];

    private static readonly Dictionary<string, ExerciseOption[]> Choices = Groups.Concat(Guides)
        .ToDictionary(g => g.Id, g => g.Options.Length == 0 ? [new ExerciseOption(g.Id, g.Id, g.Name)] : g.Options);

    static ExerciseCatalogue()
    {
        foreach (var study in Hanon.All)
            Choices[study.Id] = study.HanonNumber == 1 ? [new(study.Id, study.Id, "Original"), new("hanon", "hanon", "Short pattern")] : [new(study.Id, study.Id, study.Name)];
        foreach (var (parent, options) in Choices)
            foreach (var option in options) Index.Add(option.Id, (parent, option));
    }

    private static readonly Dictionary<string, (string Parent, ExerciseOption Option)> Index = [];
    public static IReadOnlyList<Exercise> Main { get; } = [.. Groups.Select(g => Exercises.Find(g.Id)! with { Name = g.Name })];
    public static IReadOnlyList<Exercise> Playable { get; } = [.. Main, .. Hanon.All];
    public static IReadOnlyList<Exercise> Reference { get; } = [.. Guides.Select(g => Exercises.Find(g.Id)! with { Name = g.Name })];
    public static string Parent(string id) => Index.TryGetValue(id, out var entry) ? entry.Parent : ExerciseFamilies.Formerly(id)?.Family ?? id;
    public static ExerciseOption? Option(string id) => Index.TryGetValue(id, out var entry) ? entry.Option : null;
    public static IReadOnlyList<ExerciseOption> Options(string id) => Choices.GetValueOrDefault(Parent(id)) ?? [];
    public static string Name(string id)
    {
        var parent = Parent(id);
        return Main.FirstOrDefault(e => e.Id == parent)?.Name ?? Reference.FirstOrDefault(e => e.Id == parent)?.Name ?? Exercises.Find(parent)?.Name ?? id;
    }
}
