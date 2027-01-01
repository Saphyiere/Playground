using Prima.Core.Generation;
using Prima.Core.Routines;

namespace Prima.UI.Practice;

/// <summary>The selected score and player settings. A routine preview reads the same choices as the player.</summary>
public sealed record DrillMusicChoice(DrillPassageOptions Options, ulong Seed, double Tempo)
{
    public static string Track(string drill) => $"drill-music:{drill}";

    public static bool UsesMusic(string drill, string? saved) => drill switch
    {
        "intervals" => true,
        "ledger" or "geography" => saved != "questions",
        "keys" or "chords" => saved == "music",
        _ => false,
    };

    public static DrillPassageOptions Initial(int step, string clefs, RoutineItem? recipe = null)
    {
        var hands = clefs == "bass" ? HandUse.Left : HandUse.Right;
        var interval = step switch { 1 when recipe is not null => 2, 3 => 5, 4 => 0, _ => 3 };
        return new(Interval: interval, Hands: recipe?.Hands ?? hands, Fifths: recipe?.Fifths ?? 0, Minor: recipe?.Minor ?? false, Step: step);
    }

    public static string Target(string drill, DrillPassageOptions options) => drill switch
    {
        "geography" when options.Jump != 0 => Target("intervals", options.Step, options.Jump),
        "chords" when options.Step == 4 && options.Hands == HandUse.Together => "Two notes per hand",
        _ => Target(drill, options.Step, options.Interval),
    };

    public static string Target(string drill, int step, int interval) => drill switch
    {
        "intervals" => interval switch { 0 => "Random", 2 => "2nds", 3 => "3rds", 8 => "Octaves", _ => $"{interval}ths" },
        "ledger" => step == 1 ? "1 line" : $"{step} lines",
        "chords" => step switch { 1 => "Two notes", 2 => "Triads", 3 => "Inversions", _ => "Four notes" },
        "geography" => step switch { 1 => "2nds and 3rds", 2 => "4ths and 5ths", 3 => "6ths and 7ths", _ => "Octaves and 9ths" },
        _ => $"{4 + step} notes",
    };

    public static string DirectionName(string direction) => direction switch
    {
        "up" => "Ascending", "down" => "Descending", "alternating" => "Alternating", _ => "Mixed",
    };
}

/// <summary>A drill: its route key, name, group (reading or technique), what you do, and how many steps its own ladder has.</summary>
public sealed record DrillInfo(string Key, string Name, string Group, string Does, int Top, bool NeedsPiano = false);

/// <summary>A drill's place on its ladder and its last result, kept as a track ("drill:{key}").</summary>
public sealed record DrillTrack(int Step, double? LastShare, double? LastResult, DateOnly? LastDay)
{
    public static DrillTrack Start { get; } = new(1, null, null, null);
}

/// <summary>The twelve drills (concept.md, Drills), in the order the list shows them.</summary>
public static class DrillCatalog
{
    public static IReadOnlyList<DrillInfo> All { get; } =
    [
        new("notes", "Notes", "Reading", "Play the note shown on the staff.", 1),
        new("endless", "Endless notes", "Reading", "One note after another until you stop: read them faster and faster, sharps and flats too.", 1),
        new("ledger", "Ledger lines", "Reading", "Follow a line beyond the staff or identify a single note up to three ledger lines away.", 3),
        new("intervals", "Intervals and shapes", "Reading", "Choose a distance from a second to an octave. Play pairs or a connected line in the direction you choose.", 4),
        new("chords", "Chords", "Reading", "Sound the notes together, then keep the beat through chord changes.", 4),
        new("keys", "Key signatures", "Reading", "Play the key's home note, or play a phrase with its sharps or flats.", 6),
        new("rhythm", "Rhythm", "Reading", "Tap the rhythm on any key. The metronome fades as you repeat it.", 12),
        new("geography", "Keyboard jumps", "Reading", "Find nearby notes by touch. Glance at a distant landing, then return to the music.", 4),
        new("playback", "Listen and play back", "Reading", "Hear a phrase on the piano, play it back, then see it written.", 3, NeedsPiano: true),
        new("scales", "Scales", "Technique", "A scale with its fingering, in time with the metronome; evenness after each run.", 1),
        new("arpeggios", "Arpeggios", "Technique", "An arpeggio, the same way, with a close look at the crossings.", 1),
        new("independence", "Finger independence", "Technique", "Play a five-note pattern, then alternate two neighboring notes with the fingers shown for each hand.", 3),
    ];

    public static DrillInfo? Find(string key) => All.FirstOrDefault(d => d.Key == key);
}
