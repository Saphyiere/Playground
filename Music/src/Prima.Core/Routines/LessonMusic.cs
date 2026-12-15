using Prima.Core.Generation;
using Prima.Core.Music;

namespace Prima.Core.Routines;

/// <summary>Realize the lesson independently of the player's saved exercise choices.</summary>
public static class LessonMusic
{
    public static PreparedRoutineItem Prepare(PreparedRoutineItem step, DateOnly day, Score? source = null)
    {
        if (step.Guide is not { } guide || step.Mei.Length > 0) return step;
        var item = step.Recipe;
        var key = new Key(item.Fifths, item.Minor);
        var seed = (ulong)day.DayNumber * 65537 + Convert.ToUInt64(RoutineCompiler.SourceRevision(item.Id)[..8], 16);
        Score score;
        switch (item.Kind)
        {
            case "reflect":
                return step;
            case "piece":
                if (source is null) throw new InvalidOperationException("This piece needs playable notation. Use the listening task or skip it.");
                score = RoutineMusic.Build(source, item with { Kind = "excerpt" });
                break;
            case "reading":
                score = PassageGenerator.Generate(Ladder.Level(item.Step), seed).Score;
                break;
            case "echo":
                score = Drills.Playback(item.Step, seed).Score;
                break;
            case "model":
                score = Model(item.TargetId);
                break;
            case "study":
                if (item.TargetId == "scales")
                    score = Technique.Scale(key, key.Minor ? guide.Form : ScaleKind.Major, guide.Octaves, item.Hands, guide.PerBeat).Score;
                else if (item.TargetId == "arpeggios")
                    score = Technique.Arpeggio(key, Math.Max(1, guide.Octaves), item.Hands, guide.Octaves == 0, guide.PerBeat).Score;
                else
                {
                    var exercise = Exercises.Find(item.TargetId) ?? throw new InvalidOperationException("Unknown study.");
                    if (!exercise.Hands.Contains(item.Hands)) throw new InvalidOperationException($"Choose an available hand for {exercise.Name}.");
                    if (ExerciseFamilies.Of(exercise.Id) is { } family)
                    {
                        var choice = family.Read(guide.Variation);
                        if (guide.Variation is not null && choice.ToString() != guide.Variation || !family.KeysOf(exercise, choice).Contains(key))
                            throw new InvalidOperationException($"Check the variation and key of {exercise.Name}.");
                        score = family.Music(key, item.Hands, choice);
                    }
                    else
                    {
                        if (!Exercises.KeysOf(exercise).Contains(key)) throw new InvalidOperationException($"Check the key of {exercise.Name}.");
                        score = exercise.Music!(key, item.Hands);
                    }
                }
                if (item.FirstBar is { } first && item.LastBar is { } last)
                {
                    if (first < score.Bars[0].Number || last > score.Bars[^1].Number) throw new InvalidOperationException($"Check the bars of {item.Title}.");
                    score = score.Excerpt(first, last);
                }
                break;
            default:
                throw new InvalidOperationException("This lesson needs a newer version of Prima.");
        }
        var expected = score.Expected();
        if (expected.Count == 0 || expected.Any(n => n.Midi is < 21 or > 108))
            throw new InvalidOperationException("This selection has no playable piano part.");
        var mei = MeiWriter.Write(score, item.Tempo);
        return step with { Mei = mei, SourceRevision = RoutineCompiler.SourceRevision(mei) };
    }

    // Each group is one bar. Empty slots are rests. A shuffle splits each beat into two tied lengths of a triplet and one.
    private static Score Model(string id)
    {
        List<Bar> bars = [];
        var spelling = new Key(id.Split('-')[0] is "blues" or "boogie" or "soul" ? -3 : 0);
        void BarOf(int[][] right, int[][]? left = null, bool shuffle = false, int? rightTie = null)
        {
            int number = bars.Count + 1;
            Voice Line(int staff, int[][] slots)
            {
                int start = 0;
                Tuplet? triplet = null;
                List<Event> events = [];
                for (var i = 0; i < slots.Length; i++)
                {
                    string name = $"p{number}s{staff}n{i}";
                    int length = Ticks.Whole / slots.Length;
                    if (shuffle && slots.Length == 8)
                    {
                        if (i % 2 == 0) triplet = new Tuplet(3, 2);
                        length = Ticks.Quarter / 3 * (i % 2 == 0 ? 2 : 1);
                    }
                    if (slots[i].Length == 0) events.Add(new Rest(name, start, length) { Hidden = slots.Length == 1, Tuplet = triplet });
                    else
                    {
                        var tones = slots[i].Select((m, j) => new Tone($"{name}t{j}", spelling.Spell(m))
                        {
                            TieToNext = staff == 1 && i == rightTie,
                            TiedFromPrevious = staff == 1 && i == rightTie + 1,
                        });
                        events.Add(new Notes(name, start, length, [.. tones]) { Tuplet = triplet });
                    }
                    start += length;
                }
                return new Voice(staff, events);
            }
            bars.Add(new Bar(number, [Line(1, right), Line(2, left ?? [[]])]));
        }
        switch (id)
        {
            case "three":
                BarOf([[60], [62], [64], [62]]);
                BarOf([[64], [62], [60], []]);
                break;
            case "answer":
                BarOf([[60], [62], [64], [67]]);
                BarOf([[67], [65]], [[48], [50], [52], [55]]);
                BarOf([[64], [62], [60], []], [[55], [53]]);
                BarOf([[60]], [[52], [50], [48], []]);
                break;
            case "groups":
                BarOf([[60], [62], [64], [60], [62], [64], [60], [62]], [[48], [48], [48], [48]]);
                BarOf([[60], [62], [60], [62], [64], [60], [62], [64]], [[48], [48], [48], [48]]);
                break;
            case "crossing":
                BarOf([[60], [62], [64], [65]]);
                BarOf([[67], [65], [64], [62]]);
                BarOf([[60]]);
                break;
            case "rock-pulse" or "rock-backbeat":
                foreach (int root in new[] { 48, 43, 45, 41 })
                {
                    int[] fifth = [root + 12, root + 19];
                    BarOf(id == "rock-pulse" ? [[]] : [[], fifth, [], fifth], [.. Enumerable.Repeat(new[] { root }, 8)]);
                }
                break;
            case "verse" or "offbeat":
                foreach (var (root, chord) in new (int, int[])[] { (48, [60, 64, 67]), (43, [59, 62, 67]), (45, [60, 64, 69]), (41, [60, 65, 69]) })
                    BarOf(id == "verse" ? [chord] : [chord, [], [], chord, [], [], [], []], [[root]]);
                break;
            case "jazz-pairs" or "jazz-roots" or "jazz-comp":
                foreach (var (root, pair) in new (int, int[])[] { (50, [65, 72]), (43, [65, 71]), (48, [64, 71]) })
                    BarOf(id == "jazz-comp" ? [pair, [], [], pair, [], [], [], []] : [pair], id == "jazz-pairs" ? null : [[root]]);
                break;
            case "jazz-ninths" or "jazz-answer":
                foreach (var (root, ninth) in new (int, int[])[] { (50, [60, 64, 65]), (43, [59, 65, 69]), (48, [59, 62, 64]) })
                    BarOf(id == "jazz-ninths" ? [ninth] : [[], ninth, [], [], [], [], ninth, []], [[root]]);
                break;
            case "boogie-walk" or "boogie-band":
                foreach (int root in new[] { 36, 41, 43, 36 })
                {
                    int[] chord = [root + 28, root + 31];
                    BarOf(id == "boogie-walk" ? [[]] : [[], chord, [], chord],
                        [[root], [root + 4], [root + 7], [root + 9], [root + 10], [root + 9], [root + 7], [root + 4]], shuffle: true);
                }
                break;
            case "blues-shuffle":
                for (var i = 0; i < 2; i++) BarOf([[]], [[48], [55], [48], [57], [48], [55], [48], [57]], shuffle: true);
                break;
            case "blues-call":
                BarOf([[60], [63], [65], [67], [70], [], [67], []], shuffle: true);
                BarOf([[65], [63], [60], [], [], [], [], []], shuffle: true);
                break;
            case "blues-roots" or "blues-turn" or "blues-end":
                int[] bass = [48, 48, 48, 48, 41, 41, 48, 48, 43, 41, 48, 43];
                foreach (var root in bass)
                {
                    if (id == "blues-roots") BarOf([[]], [[root]]);
                    else if (id == "blues-end" && bars.Count == 11) BarOf([[64, 70]], [[48]]);
                    else
                    {
                        int[] pair = root switch { 41 => [63, 69], 43 => [65, 71], _ => [64, 70] };
                        BarOf([[], pair, [], pair], [[root], [root + 7], [root], [root + 9], [root], [root + 7], [root], [root + 9]], shuffle: true);
                    }
                }
                break;
            case "soul-sus" or "soul-bass":
                BarOf([[60, 65, 67], [60, 64, 67]], id == "soul-bass" ? [[48], [], [43], []] : null);
                BarOf([[60, 65, 70], [60, 65, 69]], id == "soul-bass" ? [[41], [], [48], []] : null);
                break;
            case "gospel-line":
                BarOf([[67], [69], [67], [64]]);
                BarOf([[62], [60], [], []]);
                break;
            case "gospel-support" or "gospel-fill":
                BarOf([[60, 64, 67], [60, 65, 69]], [[48], [41]]);
                BarOf(id == "gospel-fill" ? [[60, 64, 67], [], [64], [67]] : [[60, 64, 67], []], [[48]]);
                BarOf([[59, 62, 65]], [[43]]);
                BarOf([[60, 64, 67]], [[48]]);
                break;
            case "funk-eight" or "funk-sixteen" or "funk-bass":
                for (var i = 0; i < 2; i++)
                {
                    int[] stab = [64, 67, 71];
                    int[][] rhythm = id == "funk-eight" ? [stab, [], [], stab, [], [], [], stab]
                        : [stab, [], [], [], [], [], stab, [], [], [], [], stab, [], [], stab, []];
                    BarOf(rhythm, id == "funk-bass" ? [[48], [], [43], []] : null);
                }
                break;
            case "game-loop" or "game-theme":
                foreach (int root in new[] { 45, 41, 48, 43 })
                {
                    int peak = root == 45 ? 72 : root + 28;
                    int[][] motif = [[root + 24], [root + 19], [peak], [root + 19]];
                    BarOf([.. motif, .. motif], id == "game-loop" ? null : [[root], [root + 7]]);
                }
                break;
            case "film-bass" or "film-theme" or "film-change":
                foreach (var melody in new[] { 67, 69, 67, 64 })
                {
                    int[][] figure = id == "film-change" && bars.Count == 1 ? [[41], [48], [45], [48]] : [[48], [55], [52], [55]];
                    BarOf(id == "film-bass" ? [[]] : [[melody]], [.. figure, .. figure]);
                }
                break;
            case "stride-bass" or "stride-line":
                foreach (var (root, middle, high) in new (int, int[], int)[] { (36, [52, 55, 60], 72), (41, [53, 57, 60], 69), (43, [53, 55, 59], 71), (36, [52, 55, 60], 72) })
                    BarOf(id == "stride-bass" ? [[]] : [[high], [], high == 71 ? [74] : [67], []], [[root], middle, [root + 7], middle]);
                break;
            case "rag-pulse" or "rag-bass" or "rag-tie" or "rag-tune":
                for (var i = 0; i < 2; i++)
                {
                    int[][] stride = id == "rag-pulse" ? [[48], [], [43], []] : [[48], [52, 55], [43], [52, 55]];
                    if (id == "rag-pulse" || id == "rag-bass") BarOf([[]], stride);
                    else
                    {
                        int high = id == "rag-tie" ? 64 : i == 0 ? 67 : 69;
                        int end = id == "rag-tie" ? 64 : i == 0 ? 69 : 60;
                        BarOf([[64], [], [], [high], [high], [], [end], []], stride, rightTie: 3);
                    }
                }
                break;
            case "son-clave" or "son-guajeo" or "son-return" or "son-together":
                // 3–2 son clave. The right hand enters on upbeats on the three side.
                for (var cycle = 0; cycle < (id == "son-return" ? 3 : 1); cycle++)
                {
                    bool silent = id == "son-clave" || cycle == 1;
                    BarOf(silent ? [[]] : [[], [64, 67], [], [72], [], [64, 67], [], [72]],
                        id == "son-guajeo" ? null : [[48], [], [], [48], [], [], [48], []]);
                    BarOf(silent ? [[]] : [[62, 65], [], [71], [62, 65], [71], [], [], [62, 65]],
                        id == "son-guajeo" ? null : [[], [], [48], [], [48], [], [], []]);
                }
                break;
            case "bossa-bass" or "bossa-chords" or "bossa-together":
                foreach (var (root, fifth, chord) in new (int, int, int[])[] { (48, 43, [64, 67, 71]), (41, 48, [64, 69, 72]) })
                {
                    int[][]? bassLine = id == "bossa-chords" ? null : [[root], [fifth]];
                    BarOf(id == "bossa-bass" ? [[]] : [chord, [], [], chord, [], [], chord, []], bassLine);
                    BarOf(id == "bossa-bass" ? [[]] : [[], [], chord, [], [], chord, [], []], bassLine);
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
        return new Score(new Key(0), new Meter(4, 4), bars);
    }
}
