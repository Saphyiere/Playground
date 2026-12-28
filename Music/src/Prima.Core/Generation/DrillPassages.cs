using Prima.Core.Music;

namespace Prima.Core.Generation;

/// <summary>Interval, jump and range count the starting note. Zero mixes available sizes instead of fixing one.</summary>
public sealed record DrillPassageOptions(int Interval = 3, string Direction = "mixed", HandUse Hands = HandUse.Right,
    int Fifths = 0, bool Minor = false, int Bars = 4, bool Eighths = false, int Step = 1, int Range = 8, bool Connected = false,
    int Jump = 0);

/// <summary>Metered reading practice. A seed and the selected settings determine the music for a whole run.</summary>
public static class DrillPassages
{
    // Four attacks leave only one unfamiliar chord if we always frame it with I and V–I.
    // Mix returning cadences, half cadences and loops. Zero is the tonic. Each line stays in its
    // signature, avoiding the diminished triad on degree seven in major and degree two in minor.
    private static readonly int[][] ShortMajor =
    [
        [0, 1, 4, 0], [0, 3, 4, 0], [0, 5, 4, 0], [0, 4, 3, 0],
        [0, 5, 1, 4], [0, 5, 3, 4], [0, 3, 0, 4], [0, 2, 3, 4],
        [0, 4, 5, 3], [0, 2, 5, 3], [0, 3, 4, 5], [0, 4, 1, 3],
    ];

    private static readonly int[][] ShortMinor =
    [
        [0, 2, 4, 0], [0, 3, 4, 0], [0, 5, 4, 0], [0, 5, 6, 0],
        [0, 5, 3, 4], [0, 6, 5, 4], [0, 3, 0, 4], [0, 2, 3, 4],
        [0, 5, 2, 6], [0, 6, 5, 6], [0, 3, 6, 2], [0, 2, 6, 3],
    ];

    public static Score Generate(string drill, DrillPassageOptions options, ulong seed, bool bothStaves = false)
    {
        if (options.Bars is < 1 or > 16 || options.Fifths is < -7 or > 7 || !Enum.IsDefined(options.Hands))
            throw new ArgumentOutOfRangeException(nameof(options));

        var key = new Key(options.Fifths, options.Minor);
        var rng = new Rng(seed);
        var meter = new Meter(4, 4);
        var length = drill == "chords" ? Ticks.Half : options.Eighths ? Ticks.Eighth : Ticks.Quarter;
        var perBar = meter.BarTicks / length;
        var total = options.Bars * perBar;
        // Each slot is a chord, one note or a rest, in staff positions. Parallel lines are two octaves apart.
        List<int[]> right = [], left = [];
        void Play(int pitch, int? lower = null)
        {
            right.Add([pitch]);
            left.Add([lower ?? pitch - 14]);
        }
        void Rest()
        {
            right.Add([]);
            left.Add([]);
        }

        // In a mixed set, make sure the player meets both directions even in two bars.
        var count = drill switch
        {
            "intervals" when options.Connected => total - 1,
            "intervals" or "geography" => total / 4,
            "ledger" => options.Bars,
            _ => 0,
        };
        var directions = new int[count];
        for (var i = 0; i < count; i++)
        {
            directions[i] = options.Direction switch
            {
                "up" => 1,
                "down" => -1,
                "alternating" => i % 2 == 0 ? 1 : -1,
                "mixed" => rng.Chance(0.5) ? 1 : -1,
                _ => throw new ArgumentOutOfRangeException(nameof(options.Direction)),
            };
        }
        if (count > 1 && options.Direction == "mixed" && directions.All(d => d == directions[0])) directions[^1] *= -1;

        // The tonic nearest B4, or B2 for the lower line.
        var tonic = key.Degree(0, 4).Diatonic;
        if (tonic < 31) tonic += 7;
        switch (drill)
        {
            case "intervals":
            {
                var range = options.Range;
                if (range is not (5 or 8 or 15) || options.Interval is not (0 or >= 2 and <= 8) || options.Interval > range)
                    throw new ArgumentOutOfRangeException(nameof(options.Interval));
                // Both notes must fit before we choose the starting note. Never reverse an interval at a boundary.
                var first = 34 - range / 2 + rng.Int(4) - 1;
                if (options.Connected)
                {
                    var minimum = Math.Max(1, options.Interval - 1);
                    var current = -1;
                    var moves = 0;
                    for (var i = 0; i < total; i++)
                    {
                        var sign = directions[moves];
                        if (current < 0)
                        {
                            // Leave room for the first move. Don't leave a lone pickup at the end after a reset.
                            if (i == total - 1) { Rest(); break; }
                            var lead = rng.Int(Math.Min(range - minimum, range / 2));
                            current = sign > 0 ? first + lead : first + range - 1 - lead;
                            Play(current);
                            continue;
                        }
                        var room = sign > 0 ? first + range - 1 - current : current - first;
                        if (room < minimum && options.Direction == "mixed")
                        {
                            sign = -sign;
                            room = range - 1 - room;
                        }
                        if (room < minimum)
                        {
                            Rest();
                            current = -1;
                            continue;
                        }
                        var move = options.Interval == 0 ? 1 + rng.Int(Math.Min(room, 7)) : minimum;
                        current += sign * move;
                        Play(current);
                        moves++;
                    }
                    break;
                }
                var lastLow = -1;
                var lastSize = 0;
                foreach (var sign in directions)
                {
                    var size = options.Interval;
                    if (size == 0)
                    {
                        var largest = Math.Min(8, range);
                        size = 2 + rng.Int(largest - 1);
                        if (size == lastSize) size = size == largest ? 2 : size + 1;
                    }
                    var choices = range - size + 1;
                    var low = first + rng.Int(choices);
                    if (choices > 1 && low == lastLow) low = first + (low - first + 1) % choices;
                    (lastLow, lastSize) = (low, size);
                    var high = low + size - 1;
                    Play(sign > 0 ? low : high);
                    Play(sign > 0 ? high : low);
                    // The next starting note is a new question, not an extra interval to read.
                    Rest();
                    Rest();
                }
                break;
            }
            case "ledger":
            {
                // Land on the chosen ledger line at the end of a run, counting from the outer line of each clef.
                var distance = Math.Clamp(options.Step, 1, 3) * 2;
                foreach (var sign in directions)
                {
                    var offset = distance;
                    var run = new int[perBar];
                    for (var i = perBar - 1; i >= 0; i--)
                    {
                        run[i] = offset;
                        var by = offset > i + 1 || offset > 0 && rng.Chance(0.25) ? 2 : 1;
                        offset -= by;
                    }
                    var (treble, bass) = sign > 0 ? (38, 26) : (30, 18);
                    foreach (var place in run) Play(treble + sign * place, bass + sign * place);
                }
                break;
            }
            case "geography":
            {
                // Return to the same home note. A silent subdivision gives time to move before each landing.
                var near = Math.Clamp(options.Step, 1, 4) * 2 - 1;
                if (options.Jump != 0 && (options.Jump < near + 1 || options.Jump > near + 2))
                    throw new ArgumentOutOfRangeException(nameof(options.Jump));
                var reaches = directions.Select(_ => options.Jump == 0 ? near + rng.Int(2) : options.Jump - 1).ToArray();
                if (options.Jump == 0 && count > 1 && reaches.All(d => d == reaches[0]))
                    reaches[^1] = reaches[0] == near ? near + 1 : near;
                for (var i = 0; i < count; i++)
                {
                    Play(tonic);
                    Rest();
                    Play(tonic + directions[i] * reaches[i]);
                    Rest();
                }
                break;
            }
            case "chords":
            {
                // Two attacks per bar. Longer phrases keep the dominant–tonic ending.
                var step = Math.Clamp(options.Step, 1, 4);
                var phrase = options.Bars == 2 ? rng.Pick(key.Minor ? ShortMinor : ShortMajor) : null;
                int[] middle = key.Minor ? [2, 3, 5] : [1, 3, 5];
                var previous = -1;
                for (var i = 0; i < total; i++)
                {
                    int root;
                    if (phrase is not null) root = phrase[i];
                    else if (i == 0 || i == total - 1 && total > 2) root = 0;
                    else root = i == total - 2 ? 4 : rng.Pick(middle);
                    if (root == previous) root = 0;
                    previous = root;
                    int[] shape = step switch
                    {
                        1 => [0, 2],
                        2 => [0, 2, 4],
                        3 when root != 0 => rng.Chance(0.5) ? [2, 4, 7] : [4, 7, 9],
                        3 => [0, 2, 4],
                        _ => [0, 2, 4, 7],
                    };
                    var bottom = key.Degree(root, 4).Diatonic;
                    while (bottom + shape[0] > 34) bottom -= 7;
                    if (step == 4 && options.Hands == HandUse.Together)
                    {
                        // Root and fifth in the bass, third and upper root in the treble.
                        var bass = bottom < 31 ? bottom - 7 : bottom - 14;
                        left.Add([bass, bass + 4]);
                        right.Add([bottom + 2, bottom + 7]);
                    }
                    else
                    {
                        right.Add([.. shape.Select(p => bottom + p)]);
                        left.Add([.. shape.Select(p => bottom + p - 14)]);
                    }
                }
                break;
            }
            case "keys":
            {
                // Begin and end on the tonic. Approach a signature note early, including F sharp below G in G major.
                var span = 4 + Math.Clamp(options.Step, 1, 6);
                var altered = Enumerable.Range(-3, 7).Where(d => key.Degree(d, 4).Alter != 0).OrderBy(Math.Abs).ToArray();
                var target = altered.Length > 0 ? altered[0] : rng.Chance(0.5) ? 2 : -2;
                var low = Math.Min(-(span / 2), target);
                if (target >= low + span) low = target - span + 1;
                var note = 0;
                Play(tonic);
                for (var i = 1; i < total - 1; i++)
                {
                    if (i <= Math.Abs(target) && i < total - 2) note += Math.Sign(target);
                    else if (i == total - 2 && total == 4) note = target == note ? 0 : target;
                    else
                    {
                        var remaining = total - i - 1;
                        var moves = new[] { -2, -1, 1, 2 }.Where(d => note + d >= low && note + d < low + span);
                        note += rng.Pick(moves.Where(d => Math.Abs(note + d) <= remaining * 2 && (remaining > 1 || note + d != 0)).ToArray());
                    }
                    Play(tonic + note);
                }
                Play(tonic);
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(drill));
        }

        Voice Part(int bar, int staff, IReadOnlyList<int[]> cells, bool active)
        {
            var prefix = $"d{bar}s{staff}";
            if (!active) return new Voice(staff, [new Rest(prefix, 0, meter.BarTicks) { Hidden = true }]);
            var events = new List<Event>();
            for (var i = 0; i < perBar; i++)
            {
                var index = bar * perBar + i;
                var id = $"{prefix}n{i}";
                var cell = cells[index];
                if (cell.Length == 0)
                {
                    var pair = i + 1 < perBar && cells[index + 1].Length == 0;
                    events.Add(new Rest(id, i * length, pair ? 2 * length : length));
                    if (pair) i++;
                    continue;
                }
                var tones = cell.Select((position, n) =>
                {
                    var pitch = Spelled.FromDiatonic(position);
                    return new Tone(cell.Length == 1 ? id : $"{id}t{n}", pitch with { Alter = key.AlterOf(pitch.Step) });
                }).ToList();
                events.Add(new Notes(id, i * length, length, tones));
            }
            return new Voice(staff, events);
        }
        // The player can keep both lines visible without changing a single-hand stack into a split chord.
        var bars = Enumerable.Range(0, options.Bars).Select(b => new Bar(b + 1,
            [Part(b, 1, right, bothStaves || options.Hands != HandUse.Left), Part(b, 2, left, bothStaves || options.Hands != HandUse.Right)])).ToList();
        return new Score(key, meter, bars);
    }
}
