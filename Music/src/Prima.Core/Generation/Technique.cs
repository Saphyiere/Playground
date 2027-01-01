using Prima.Core.Music;

namespace Prima.Core.Generation;

public enum ScaleKind
{
    Major,
    HarmonicMinor,
    MelodicMinor,
    Arpeggio,
    /// <summary>Up and down a triad within a fifth: the first arpeggio step.</summary>
    BrokenTriad,
    /// <summary>A minor scale as its signature has it, nothing raised: RCM asks it from Preparatory B.</summary>
    NaturalMinor,
}

public enum HandUse
{
    Right,
    Left,
    Together,
}

/// <summary>A note of a technique run: its id on the sheet, key, finger, place in the run, and whether a crossing or the tonic comes next.</summary>
public sealed record TechniqueNote(string Id, int Midi, int Finger, int Index, bool CrossingNext, bool SeamNext);

/// <summary>A scale or arpeggio to play: its score with fingering, each hand's notes in order, and how many notes to a beat.</summary>
public sealed record TechniqueItem(string Name, Key Key, ScaleKind Kind, int Octaves, HandUse Hands, Score Score, IReadOnlyList<TechniqueNote> Right, IReadOnlyList<TechniqueNote> Left, int NotesPerBeat)
{
    /// <summary>Its notes' value where it's written in other than its own ("in eighths", as RCM writes a scale), else null.</summary>
    public string? Written { get; init; }

    /// <summary>The original progress key for a pattern whose displayed name now depends on the hand.</summary>
    internal string? ProgressKey { get; init; }

    /// <summary>
    /// What its progress is kept under: its name, its octaves past one, as more octaves are their own item, and its notes' value
    /// where that's not its own, since a tempo means another speed in eighths than in sixteenths.
    /// </summary>
    public string Id => ProgressKey ?? (Octaves > 1 ? $"{Name}, {Octaves} octaves" : Name) + (Written is null ? "" : $", {Written}");
}

/// <summary>
/// The scale book: the standard fingerings for every major and minor scale (one octave going up, repeated for more), and
/// arpeggios with separate fingerings for the starting tonic, crossings and turnaround, written as runs up and down.
/// </summary>
public static class Technique
{
    // One octave up, eight notes, tonic to tonic: right hand, then left.
    private static readonly Dictionary<int, (int[] Right, int[] Left)> Major = new()
    {
        [0] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [1] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [2] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [3] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [4] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [5] = ([1, 2, 3, 1, 2, 3, 4, 5], [4, 3, 2, 1, 4, 3, 2, 1]),
        [6] = ([2, 3, 4, 1, 2, 3, 1, 2], [4, 3, 2, 1, 3, 2, 1, 4]),
        [7] = ([2, 3, 1, 2, 3, 4, 1, 2], [3, 2, 1, 4, 3, 2, 1, 3]),
        [-1] = ([1, 2, 3, 4, 1, 2, 3, 4], [5, 4, 3, 2, 1, 3, 2, 1]),
        [-2] = ([4, 1, 2, 3, 1, 2, 3, 4], [3, 2, 1, 4, 3, 2, 1, 3]),
        [-3] = ([3, 1, 2, 3, 4, 1, 2, 3], [3, 2, 1, 4, 3, 2, 1, 3]),
        [-4] = ([3, 4, 1, 2, 3, 1, 2, 3], [3, 2, 1, 4, 3, 2, 1, 3]),
        [-5] = ([2, 3, 1, 2, 3, 4, 1, 2], [3, 2, 1, 4, 3, 2, 1, 3]),
        [-6] = ([2, 3, 4, 1, 2, 3, 1, 2], [4, 3, 2, 1, 3, 2, 1, 4]),
        [-7] = ([1, 2, 3, 1, 2, 3, 4, 5], [4, 3, 2, 1, 4, 3, 2, 1]),
    };

    private static readonly Dictionary<int, (int[] Right, int[] Left)> Minor = new()
    {
        [0] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [1] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [2] = ([1, 2, 3, 1, 2, 3, 4, 5], [4, 3, 2, 1, 4, 3, 2, 1]),
        [3] = ([3, 4, 1, 2, 3, 1, 2, 3], [4, 3, 2, 1, 3, 2, 1, 4]),
        [4] = ([3, 4, 1, 2, 3, 1, 2, 3], [3, 2, 1, 4, 3, 2, 1, 3]),
        [5] = ([3, 4, 1, 2, 3, 1, 2, 3], [3, 2, 1, 3, 2, 1, 4, 3]),
        [6] = ([3, 1, 2, 3, 4, 1, 2, 3], [2, 1, 4, 3, 2, 1, 3, 2]),
        [7] = ([4, 1, 2, 3, 1, 2, 3, 4], [2, 1, 3, 2, 1, 4, 3, 2]),
        [-1] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [-2] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [-3] = ([1, 2, 3, 1, 2, 3, 4, 5], [5, 4, 3, 2, 1, 3, 2, 1]),
        [-4] = ([1, 2, 3, 4, 1, 2, 3, 4], [5, 4, 3, 2, 1, 3, 2, 1]),
        [-5] = ([4, 1, 2, 3, 1, 2, 3, 4], [2, 1, 3, 2, 1, 4, 3, 2]),
        [-6] = ([3, 1, 2, 3, 4, 1, 2, 3], [2, 1, 4, 3, 2, 1, 3, 2]),
        [-7] = ([3, 4, 1, 2, 3, 1, 2, 3], [3, 2, 1, 3, 2, 1, 4, 3]),
    };

    /// <summary>A major scale's fingering over one octave going up, tonic to tonic: the right hand's, then the left's.</summary>
    public static (int[] Right, int[] Left) MajorFingers(Key key) => Major[Math.Clamp(key.Fifths, -7, 7)];

    /// <summary>A key's scale fingering over one octave going up, tonic to tonic, a minor key's as its harmonic scale has it: the right hand's, then the left's.</summary>
    public static (int[] Right, int[] Left) Fingers(Key key) => (key.Minor ? Minor : Major)[Math.Clamp(key.Fifths, -7, 7)];

    /// <summary>The order keys come in, by the boards' ladder: C, G, F, D and their minors first, then a sharp or flat more each.</summary>
    public static IReadOnlyList<Key> Order { get; } =
    [
        new(0), new(0, true), new(1), new(-1), new(2), new(1, true), new(-1, true), new(3), new(-2), new(2, true), new(-2, true),
        new(-3), new(4), new(3, true), new(-3, true), new(5), new(-4), new(4, true), new(-4, true), new(-5), new(6), new(5, true),
        new(-5, true), new(-6, true),
    ];

    /// <summary>
    /// A scale up and down over <paramref name="octaves"/>, in sixteenths (eighths for one octave at the start), ending on a held
    /// tonic; or in the notes <paramref name="perBeat"/> asks for (2 for eighths, as RCM writes its scales).
    /// </summary>
    public static TechniqueItem Scale(Key key, ScaleKind kind, int octaves, HandUse hands, int perBeat = 0)
    {
        var minor = kind is ScaleKind.HarmonicMinor or ScaleKind.MelodicMinor or ScaleKind.NaturalMinor;
        var sound = key with { Minor = minor };
        var (right, left) = (minor ? Minor : Major)[Math.Clamp(key.Fifths, -7, 7)];
        int Degree(int i) => i;
        Spelled Pitch(int degree, int octave, bool up)
        {
            var p = sound.Degree(degree, octave);
            var inScale = ((degree % 7) + 7) % 7;
            if (kind == ScaleKind.HarmonicMinor && inScale == 6) p = p with { Alter = p.Alter + 1 };
            if (kind == ScaleKind.MelodicMinor && up && inScale is 5 or 6) p = p with { Alter = p.Alter + 1 };
            return p;
        }

        var count = 7 * octaves;
        var upDegrees = Enumerable.Range(0, count + 1).Select(Degree).ToList();
        var degrees = upDegrees.Select(d => (d, true)).Concat(upDegrees.AsEnumerable().Reverse().Skip(1).Select(d => (d, false))).ToList();
        int RightFinger(int i) => i == count ? right[7] : right[i % 7];
        int LeftFinger(int i) => i == 0 ? left[0] : left[((i - 1) % 7) + 1];
        int Finger(int index, bool rh) { var i = index <= count ? index : 2 * count - index; return rh ? RightFinger(i) : LeftFinger(i); }
        var name = $"{sound.Name}{(kind == ScaleKind.MelodicMinor ? " melodic" : kind == ScaleKind.HarmonicMinor ? " harmonic" : kind == ScaleKind.NaturalMinor ? " natural" : "")} scale";
        var (rightOctave, leftOctave) = Octaves(octaves);
        var own = octaves == 1 ? 2 : 4;
        return Build(name, sound, kind, octaves, hands, degrees.Select((x, i) => (Pitch(x.d, rightOctave, x.Item2), Finger(i, true))).ToList(), degrees.Select((x, i) => (Pitch(x.d, leftOctave, x.Item2), Finger(i, false))).ToList(), perBeat > 0 ? perBeat : own)
            with { Written = perBeat > 0 && perBeat != own ? Value(perBeat) : null };
    }

    // A note value by how many go to a beat, as an item's id names it.
    private static string Value(int perBeat) => perBeat switch { 1 => "in quarters", 2 => "in eighths", 3 => "in triplets", 4 => "in sixteenths", _ => $"{perBeat} to a beat" };

    /// <summary>
    /// An arpeggio up and down over <paramref name="octaves"/> (or a broken triad within a fifth), in eighths, or in the notes
    /// <paramref name="perBeat"/> asks for.
    /// </summary>
    public static TechniqueItem Arpeggio(Key key, int octaves, HandUse hands, bool brokenTriad = false, int perBeat = 0)
    {
        if (brokenTriad)
        {
            int[] steps = [0, 2, 4, 2, 0];
            var rightTriad = steps.Select((d, i) => (key.Degree(d, 4), new[] { 1, 3, 5, 3, 1 }[i])).ToList();
            var leftTriad = steps.Select((d, i) => (key.Degree(d, 3), new[] { 5, 3, 1, 3, 5 }[i])).ToList();
            return Build($"{key.Name} broken triad", key, ScaleKind.BrokenTriad, 1, hands, rightTriad, leftTriad, 1);
        }

        // Start, third, fifth, intermediate tonic, top tonic. In B♭ major for example the right hand starts
        // on 2, then repeats 1–2–4. B♭ minor has its white key on the fifth. F♯ major and E♭ minor are all black.
        (int[] Right, int[] Left) pattern = (key.TonicPitchClass, key.Minor) switch
        {
            (10, true) => ([2, 3, 1, 2, 2], [3, 2, 1, 3, 2]),
            (6, false) => ([1, 2, 3, 1, 5], [5, 3, 2, 1, 1]),
            (1 or 8, _) or (3 or 10, false) or (6, true) => ([2, 1, 2, 4, 4], [2, 1, 4, 2, 2]),
            _ => ([1, 2, 3, 1, 5], [5, 4, 2, 1, 1]),
        };
        var count = 3 * octaves;
        var up = Enumerable.Range(0, count + 1).Select(i => i / 3 * 7 + new[] { 0, 2, 4 }[i % 3]).ToList();
        var degrees = up.Concat(up.AsEnumerable().Reverse().Skip(1)).ToList();
        int Finger(int index, int[] fingers)
        {
            var i = Math.Min(index, 2 * count - index);
            return i == 0 ? fingers[0] : i == count ? fingers[4] : fingers[(i - 1) % 3 + 1];
        }
        var (rightOctave, leftOctave) = Octaves(octaves);
        var right = degrees.Select((d, i) => (key.Degree(d, rightOctave), Finger(i, pattern.Right))).ToList();
        var left = degrees.Select((d, i) => (key.Degree(d, leftOctave), Finger(i, pattern.Left))).ToList();
        return Build($"{key.Name} arpeggio", key, ScaleKind.Arpeggio, octaves, hands, right, left, perBeat > 0 ? perBeat : 2)
            with { Written = perBeat > 0 && perBeat != 2 ? Value(perBeat) : null };
    }

    /// <summary>
    /// Five-finger position followed by two neighbour alternations, each a bar of sixteenths with fixed fingering.
    /// </summary>
    public static TechniqueItem FingerPattern(Key key, int step, HandUse hands)
    {
        var (rightOctave, leftOctave) = Octaves(1);
        (int[] Degrees, int[] Right, int[] Left) pattern = step switch
        {
            <= 1 => ([0, 1, 2, 3, 4, 3, 2, 1, 0], [1, 2, 3, 4, 5, 4, 3, 2, 1], [5, 4, 3, 2, 1, 2, 3, 4, 5]),
            2 => ([2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2], [3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3], [3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3]),
            _ => ([3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3], [4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4], [2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2]),
        };
        // The left hand plays the same notes an octave down, so its trill pair is 3–2 or 2–1 by position; the right hand's are the weak ones.
        var right = pattern.Degrees.Select((d, i) => (key.Degree(d, rightOctave), pattern.Right[i])).ToList();
        var left = pattern.Degrees.Select((d, i) => (key.Degree(d, leftOctave), pattern.Left[i])).ToList();
        var id = step <= 1 ? $"{key.Name} {FivePattern}" : $"{key.Name} trill, {(step == 2 ? FirstPair : SecondPair)}";
        return Build(PatternName(id, hands), key, ScaleKind.BrokenTriad, 1, hands, right, left, 4) with { ProgressKey = id };
    }

    // What the progress ids say, as they were first kept; PatternName says them as the screen does.
    private const string FivePattern = "five-finger pattern", FirstPair = "fingers 3 and 4", SecondPair = "fingers 4 and 5";

    /// <summary>
    /// Old progress IDs name only the right hand, and the five notes as a pattern. Use the actual fingers and the name the
    /// exercises have now on screen, including for earlier runs.
    /// </summary>
    public static string PatternName(string id, HandUse hands) =>
        id.Replace(FirstPair, TrillFingers(2, hands), StringComparison.Ordinal).Replace(SecondPair, TrillFingers(3, hands), StringComparison.Ordinal)
            .Replace(FivePattern, "five-note scale", StringComparison.Ordinal);

    public static string TrillFingers(int step, HandUse hands)
    {
        var (rh, lh) = step == 2 ? ("3–4", "3–2") : ("4–5", "2–1");
        return hands switch { HandUse.Right => rh, HandUse.Left => lh, _ => $"RH {rh} · LH {lh}" };
    }

    // Where each hand starts, so runs stay near their staves: an octave apart for one octave, further apart for more.
    private static (int Right, int Left) Octaves(int octaves) => octaves switch { <= 1 => (4, 3), 2 => (4, 2), _ => (3, 1) };

    // Lays the run out in bars of 4/4: the notes at the given speed, the last one held to the end of its bar, fingering printed.
    private static TechniqueItem Build(string name, Key key, ScaleKind kind, int octaves, HandUse hands, List<(Spelled Pitch, int Finger)> right, List<(Spelled Pitch, int Finger)> left, int perBeat)
    {
        var step = Ticks.Quarter / perBeat;
        var tonicClass = key.TonicPitchClass;
        List<TechniqueNote> Notes(List<(Spelled Pitch, int Finger)> run, string prefix) => run.Select((n, i) =>
        {
            var next = i + 1 < run.Count ? run[i + 1] : default;
            var crossing = i + 1 < run.Count && (n.Finger == 1 && next.Finger >= 3 || n.Finger >= 3 && next.Finger == 1);
            var seam = i + 1 < run.Count && i + 1 < run.Count - 1 && ((next.Pitch.Midi % 12) + 12) % 12 == tonicClass;
            return new TechniqueNote($"{prefix}{i}", n.Pitch.Midi, n.Finger, i, crossing, seam);
        }).ToList();

        var rightNotes = hands == HandUse.Left ? [] : Notes(right, "r");
        var leftNotes = hands == HandUse.Right ? [] : Notes(left, "l");
        var total = right.Count;
        var bars = new List<Bar>();
        var ticks = (total - 1) * step + Ticks.Quarter;
        var barCount = (ticks + Ticks.Whole - 1) / Ticks.Whole;
        for (var b = 0; b < barCount; b++)
        {
            var voices = new List<Voice>();
            foreach (var (staff, run, notes) in new[] { (1, right, rightNotes), (2, left, leftNotes) })
            {
                var events = new List<Event>();
                var at = 0;
                for (var i = 0; i < total; i++)
                {
                    var start = i * step - b * Ticks.Whole;
                    var length = i == total - 1 ? Ticks.Quarter : step;
                    if (start < 0 || start >= Ticks.Whole) continue;
                    if (notes.Count == 0) continue;

                    events.Add(new Notes(notes[i].Id, start, length, [new Tone(notes[i].Id, run[i].Pitch) { Finger = run[i].Finger }]));
                    at = start + length;
                }
                for (var rest = 0; at < Ticks.Whole; rest++)
                {
                    var length = new[] { 960, 480, 240, 120 }.First(l => l <= Ticks.Whole - at && at % l == 0);
                    events.Add(new Rest($"s{staff}b{b}r{rest}", at, length) { Hidden = notes.Count == 0 });
                    at += length;
                }
                voices.Add(new Voice(staff, events));
            }
            bars.Add(new Bar(b + 1, voices));
        }
        return new TechniqueItem(name, key, kind, octaves, hands, new Score(key, new Meter(4, 4), bars) { Title = name }, rightNotes, leftNotes, perBeat);
    }
}

/// <summary>
/// What a technique drill plays, chosen freely whatever the reading level, or the day's: the key, a minor scale's form, the
/// octaves (0 for an arpeggio's broken triad within a fifth), the hands, and finger independence's pattern (1 the five-finger
/// pattern, 2 the 3–4 trill, 3 the 4–5 trill).
/// </summary>
public sealed record TechniqueChoice(Key Key, ScaleKind Form, int Octaves, HandUse Hands, int Pattern)
{
    /// <summary>How many notes to a beat it's written in, where that's asked (2 for RCM's eighths); 0 for the drill's own.</summary>
    public int PerBeat { get; init; }

    /// <summary>The scale, arpeggio or pattern for drill "scales", "arpeggios" or "independence".</summary>
    public TechniqueItem Item(string drill) => drill switch
    {
        "arpeggios" => Octaves <= 0 ? Technique.Arpeggio(Key, 1, Hands, brokenTriad: true) : Technique.Arpeggio(Key, Octaves, Hands, perBeat: PerBeat),
        "independence" => Technique.FingerPattern(Key with { Minor = false }, Pattern, Hands),
        _ => Technique.Scale(Key, Key.Minor ? Form switch { ScaleKind.MelodicMinor or ScaleKind.NaturalMinor => Form, _ => ScaleKind.HarmonicMinor } : ScaleKind.Major, Math.Max(1, Octaves), Hands, PerBeat),
    };

    /// <summary>
    /// The day's: the plan's key for the drill, at the octaves the reading level gives (one to level 2, two to 6, three to 9, then
    /// four; an arpeggio starts as a broken triad at level 1), a minor scale melodic every other day from level 6.
    /// </summary>
    public static TechniqueChoice Today(string drill, Key scaleKey, Key arpeggioKey, int level, int pattern, DateOnly day)
    {
        var octaves = level <= 2 ? 1 : level <= 6 ? 2 : level <= 9 ? 3 : 4;
        return drill switch
        {
            "arpeggios" => new(arpeggioKey, ScaleKind.Arpeggio, level <= 1 ? 0 : Math.Min(octaves, 2 + level / 6), HandUse.Right, pattern),
            "independence" => new(scaleKey with { Minor = false }, ScaleKind.Major, 1, HandUse.Right, pattern),
            _ => new(scaleKey, scaleKey.Minor && level >= 6 && day.DayNumber % 2 == 1 ? ScaleKind.MelodicMinor : ScaleKind.HarmonicMinor, octaves, HandUse.Right, pattern),
        };
    }
}

/// <summary>
/// The rhythm drill's material (RCM's shape): one bar of beat, then the rhythm on one line, 2 bars at the early levels, 4 in the
/// middle and 4 to 6 at the top, from the level's figures.
/// </summary>
public static class RhythmDrill
{
    public static Score Generate(int level, ulong seed)
    {
        var bars = level <= 4 ? 2 : level <= 8 ? 4 : 4 + (int)(seed % 3);
        var spec = Ladder.Level(level) with { Hands = Hands.One, Bars = (bars, bars), Keys = [new Key(0)], Pickups = false, FixedPosition = true, Span = 5 };
        var passage = PassageGenerator.Generate(spec, seed);
        var line = new Spelled(Step.B, 0, 4);
        var meter = passage.Score.Meter;
        var beatEvents = Enumerable.Range(0, meter.Beats).Select(b => (Event)new Notes($"beat{b}", b * meter.BeatTicks, meter.BeatTicks, [new Tone($"beat{b}", line)])).ToList();
        var rhythmBars = passage.Score.Bars.Select(bar =>
        {
            var voice = bar.Voices.Where(v => v.Events.OfType<Notes>().Any()).DefaultIfEmpty(bar.Voices[0]).First();
            var events = voice.Events.Select(e => e switch
            {
                Notes n => n with { Tones = [new Tone(n.Id, line) { TieToNext = n.Tones[0].TieToNext, TiedFromPrevious = n.Tones[0].TiedFromPrevious }] },
                Rest r => r with { Hidden = false },
                _ => e,
            }).Where(e => e is not ClefChange).ToList();
            return new Bar(bar.Number + 1, [new Voice(1, events)]);
        }).ToList();
        return new Score(new Key(0), meter, [new Bar(1, [new Voice(1, beatEvents)]), .. rhythmBars]) { RhythmOnly = true };
    }
}
