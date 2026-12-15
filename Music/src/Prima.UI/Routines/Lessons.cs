using System.Text.Json;
using Prima.Core.Generation;
using Prima.Core.Routines;
using static Prima.Core.Generation.HandUse;

namespace Prima.UI.Routines;

/// <summary>Local lesson editions. The revision changes with the instructions or the musical recipe.</summary>
public static class Lessons
{
    public const string First = "First contact", Early = "Early beginner", Basic = "Established beginner",
        Developing = "Early intermediate", Middle = "Intermediate", Fluent = "Late intermediate", Advanced = "Advanced", Specialist = "Specialist";

    public delegate void RegisterLesson(string key, string group, string level, string name, string goal, string requires, params PreparedRoutineItem[] steps);

    public static IReadOnlyList<RoutineDefinition> All { get; } = Build();

    private static List<RoutineDefinition> Build()
    {
        List<RoutineDefinition> lessons = [];

        void Add(string key, string group, string level, string name, string goal, string requires, params PreparedRoutineItem[] steps)
        {
            var items = steps.Select((p, i) => p with { Recipe = p.Recipe with { Id = $"{key}-{i + 1}" } }).ToList();
            var stamp = RoutineCompiler.SourceRevision(JsonSerializer.Serialize(new { group, level, name, goal, requires, items }));
            var revision = $"lesson-{key}-{stamp[..12]}";
            var date = DateTimeOffset.UnixEpoch.AddSeconds(-lessons.Count);
            lessons.Add(new(key, revision, date, name, goal, new(items.Sum(i => i.Recipe.Minutes), goal), new(date, []),
                null, "prima", "", items) { StandardKey = key, Collection = group, Stage = level, Prerequisite = requires });
        }

        DailyLessons.Register(Add);
        FocusLessons.Register(Add);
        Add("even-scales", "Technique", Basic, "Smooth thumb crossings",
            "Let the thumb land on F without a gap or accent.", "Play C to G in the right hand at a comfortable pulse.",
            Study("five", 1, "Find a soft pulse", "Play C to G and back in the right hand.", "Which note stands out?", "Use just C, D and E."),
            Study("thumb-three", 2, "Join E to F", "Play just the first group. Move from finger 3 on E to the thumb on F, then reverse.",
                "Keep F as quiet as E.", "Try E, F and G without a beat.", variation: "under=3", last: 1),
            Study("thumb-three", 2, "Find the pulse", "Count each group aloud.", "Keep the crossing in time.", "Slow the beat.", tempo: 48, variation: "under=3", last: 1),
            Study("scales", 2, "One octave in C", "Cross in both directions. Play two notes per click.", "Listen for a bump at F.", "Repeat only the crossing.", tempo: 48),
            Model("crossing", 2, "A small tune", "Shape the phrase toward G.", "Is the high point G, with a quiet F?", "Sing it first."),
            Study("five", 1, "Return to the opening", "Compare the original five notes.", "Does the pulse feel even?", "Play slowly."));

        Add("hanon-focus", "Hanon", Developing, "Hanon — Light returns and rotation",
            "Keep the recurring high note light as the lower notes move.", "Reach each note comfortably in succession. Release between tries.",
            Study("hanon-06", 1, "Hear the return", "Listen to C–A–G–A. Find the first four notes silently.",
                "Hear how often A returns.", "Try C–G–E–G.", last: 1, listen: true),
            Study("hanon-06", 1, "No. 6 · right hand", "Play the first bar with a small comfortable turn.", "Let A return without an accent.", "Try the first four notes.", last: 1),
            Study("hanon-06", 1, "No. 6 · steady beat", "Keep four quiet notes to the beat.", "Can you hear the lower line?", "Reduce the tempo.", tempo: 36, last: 1),
            Study("hanon-05", 1, "No. 5 · changing reaches", "Compare the second half of bar one. F now leads to G.", "Keep the change light.", "Play F to G alone.", last: 1),
            Study("alberti", 1, "Accompany a tune", "Try the same light return in your left hand. Sing over it.", "Keep the upper note below the voice.", "Block the chord first.", Left, last: 1),
            Study("hanon-06", 1, "Compare the return", "Return to the first bar after the change of hand.", "Does the return still sound easy?", "Use one group.", last: 1));

        Add("pop", "Contemporary", Basic, "Pop · accompany a verse",
            "Keep a verse moving through C, G, Am and F.", "Recognize a root and a three-note chord.",
            Study("inversions", 2, "Close chord shapes", "Play one shape at a time. Find the nearest G chord from C.", "Listen for common tones.", "Find the bass note first."),
            Study("four-chords", 3, "Four changes", "Play C–G–Am–F. Left hand plays roots.", "Keep the right hand close.", "Play roots alone.", Together),
            Model("verse", 3, "One chord per bar", "Count four beats per change and sing a verse.", "Keep time from G to Am.", "Sing over roots only.", Together, 64),
            Model("offbeat", 3, "An offbeat answer", "Listen to the offbeat, then leave room for the singer.", "Keep the chord change on time.", "Tap the rhythm.", Together, 64),
            Reflect(1, "Restart at Am", "Start from Am without a lead-in. Try the loop in G another day.", "Can the voice enter on time?", "Hum over a single bass note."));

        HanonLessons.Register(Add);
        ClassicalLessons.Register(Add);
        ContemporaryLessons.Register(Add);
        return lessons;
    }

    public static PreparedRoutineItem Study(string target, int minutes, string title, string purpose, string listenFor, string easier,
        HandUse hands = Right, int tempo = 0, int fifths = 0, bool minor = false, int? last = null, string? variation = null,
        bool listen = false, int first = 1, int octaves = 1, int perBeat = 2, ScaleKind form = ScaleKind.Major) =>
        new(new RoutineItem { Kind = "study", TargetId = target, Minutes = minutes, Title = title, Purpose = purpose,
            Mode = listen ? "listen" : tempo > 0 ? "time" : "wait", Hands = hands, Tempo = tempo == 0 ? 48 : tempo, Fifths = fifths, Minor = minor,
            FirstBar = last.HasValue ? first : null, LastBar = last }, "", null)
        { Guide = new(listenFor, easier, variation, form, octaves, perBeat) };

    public static PreparedRoutineItem Model(string target, int minutes, string title, string purpose, string listenFor, string easier,
        HandUse hands = Right, int tempo = 0) =>
        new(new RoutineItem { Kind = "model", TargetId = target, Minutes = minutes, Title = title, Purpose = purpose, Hands = hands,
            Mode = tempo > 0 ? "time" : "wait", Tempo = tempo == 0 ? 60 : tempo }, "", null) { Guide = new(listenFor, easier) };

    public static PreparedRoutineItem Read(int minutes, int level = 1) =>
        new(new RoutineItem { Kind = "reading", TargetId = "sight-read", Minutes = minutes, Title = "Fresh reading",
            Purpose = "Find the first notes, count in and read once without stopping.", Mode = "time", Step = level, Tempo = 60 },
            "", null) { Guide = new("Keep the pulse through a slip.", "Tap the rhythm before restoring pitches.") };

    public static PreparedRoutineItem Piece(string id, int first, int last, int minutes, string title, string purpose, string listenFor, string easier,
        HandUse hands = Together, int tempo = 0) =>
        new(new RoutineItem { Kind = "piece", TargetId = "source", Minutes = minutes, Title = title, Purpose = purpose, Hands = hands,
            Mode = tempo > 0 ? "time" : "wait", Tempo = tempo == 0 ? 56 : tempo, FirstBar = first, LastBar = last },
            "", null) { Guide = new(listenFor, easier, PieceId: id) };

    public static PreparedRoutineItem Echo(int minutes, int step = 1) =>
        new(new RoutineItem { Kind = "echo", TargetId = "playback", Minutes = minutes, Title = "Echo two bars",
            Purpose = "Listen, sing the shape and play it back. Reveal the notes to compare.", Mode = "wait", Step = step, Tempo = 60 },
            "", null) { Guide = new("Keep the last note full length.", "Show the phrase and sing it one bar at a time.") };

    public static PreparedRoutineItem Reflect(int minutes, string title, string purpose, string listenFor, string easier) =>
        new(new RoutineItem { Kind = "reflect", TargetId = "self", Minutes = minutes, Title = title, Purpose = purpose, Mode = "self" },
            "", null) { Guide = new(listenFor, easier) };
}
