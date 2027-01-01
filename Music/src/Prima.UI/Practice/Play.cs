using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Practice;
using Prima.Core.Scoring;
using Prima.UI.Components;

namespace Prima.UI.Practice;

/// <summary>How a run follows you: in time with the click, or waiting at each note until its keys are played.</summary>
public enum PlayMode
{
    InTime,
    WaitForMe,
}

/// <summary>
/// What a run plays: its score (the metre, the key and the ornaments come from it), the notes to play (all of them, or some: one
/// hand's, or from a bar on), and the tick the run counts from, which is its beat 0 (bar 1's downbeat, or the bar it starts at).
/// </summary>
public sealed record PlayMusic(Score Score, IReadOnlyList<ExpectedNote> Notes, long FromTick = 0)
{
    /// <summary>What the piano plays along In time (Duet): each key, its beat from the run's beat 0, and how many beats.</summary>
    public IReadOnlyList<(int Midi, double Beat, double Beats)>? PianoPart { get; init; }

    /// <summary>Read ahead: how much of the music shows ahead of the cursor, in quarters; the rest is covered In time.</summary>
    public double? ReadAheadQuarters { get; init; }

    /// <summary>
    /// The bars the run plays, in order, by their place in the score: a repeat's or a loop's as often as they're played. Null for
    /// every bar, once through.
    /// </summary>
    public IReadOnlyList<int>? Order { get; init; }

    /// <summary>A loop: the run is its first this-many bars again and again, each time round a pass. Null when it isn't one.</summary>
    public int? LoopBars { get; init; }

    /// <summary>Where a restarted loop enters its first pass. Later passes play the whole original selection.</summary>
    public int EntryIndex { get; init; }

    public PlayMusic EnterLoopAt(int bar)
    {
        if (Order is null || LoopBars is not { } count) return this;
        var entry = 0;
        while (entry < count && Score.Bars[Order[entry]].Number != bar) entry++;
        if (entry == 0 || entry == count) return this;
        var start = Score.BarTimes([.. Order.Take(entry + 1)])[entry].Start;
        var at = 0;
        while (at < Notes.Count && Notes[at].Tick < start) at++;
        var offset = (start - FromTick) / (double)BeatTicks;
        return this with
        {
            EntryIndex = entry, FromTick = start,
            Notes = Notes is ExpectedNote[] array ? new ArraySegment<ExpectedNote>(array, at, array.Length - at) : [.. Notes.Skip(at)],
            PianoPart = PianoPart is null ? null : [.. PianoPart.Where(n => n.Beat >= offset).Select(n => (n.Midi, n.Beat - offset, n.Beats))],
        };
    }

    /// <summary>
    /// The bars that go round when the play bar's Loop is on, by their place in the score, in order: an exercise's without its
    /// close, so the pattern goes straight on. Null: every bar.
    /// </summary>
    public IReadOnlyList<int>? Round { get; init; }

    /// <summary>
    /// The run round and round: its round (<see cref="Round"/>) <paramref name="times"/> over, each time a pass, with the notes it
    /// asked for (one hand's, say) each time round. What the play bar's Loop plays.
    /// </summary>
    public PlayMusic Looped(int times)
    {
        var round = Round ?? [.. Enumerable.Range(0, Score.Bars.Count)];
        IReadOnlyList<int> order = [.. Enumerable.Repeat(round, Math.Max(1, times)).SelectMany(r => r)];
        var asked = Notes.Select(n => n.WrittenId).ToHashSet();
        return this with { Notes = [.. Score.Performed(order).Where(n => asked.Contains(n.WrittenId))], Order = order, LoopBars = round.Count, PianoPart = null };
    }

    /// <summary>
    /// How many times round fill half an hour at a tempo (the first metre's beats a minute): as good as until stopped, without
    /// a run so long that its path and its notes weigh on the tablet (some twelve hundred bars at most).
    /// </summary>
    public int TimesRound(double tempo)
    {
        var round = Round ?? [.. Enumerable.Range(0, Score.Bars.Count)];
        var beats = Score.BarTimes(round).Sum(b => b.Length) / (double)BeatTicks;
        return (int)Math.Clamp(Math.Ceiling(30 * tempo / Math.Max(1, beats)), 2, Math.Max(2, 1200 / Math.Max(1, round.Count)));
    }

    public int BeatTicks => Score.Meter.BeatTicks;

    /// <summary>The opening pickup's length: Verovio's times count from the very start, a pickup's notes included.</summary>
    public long PickupTicks => Score.Bars.Count > 0 && Score.Bars[0].Number == 0 ? Score.Bars[0].Length ?? 0 : 0;

    /// <summary>
    /// Notes with a trill, mordent or turn (on the note or its chord), or grace notes before them, whose keys around them aren't
    /// slips: each time they're played. Grace notes aren't scored, so the keys a tone or two from the note they lead into are
    /// taken as theirs. And the first strike of a tremolo, whose keys struck again until it ends are part of it.
    /// </summary>
    public IReadOnlySet<string> Ornamented
    {
        get
        {
            var marked = Score.AllMarks.Where(m => m.Kind is MarkKind.Trill or MarkKind.Mordent or MarkKind.Turn).Select(m => m.StartId).ToHashSet();
            foreach (var events in Score.Bars.SelectMany(b => b.Voices).Select(v => v.Events.OfType<Notes>().ToList()))
            {
                for (var i = 1; i < events.Count; i++)
                {
                    if (events[i - 1].Grace && !events[i].Grace) marked.UnionWith(events[i].Tones.Select(t => t.Id));
                }
            }
            var ornamented = NotesOf(marked);
            ornamented.UnionWith(Notes.Where(n => n.TremoloKeys.Count > 0).Select(n => n.Id));
            return ornamented;
        }
    }

    /// <summary>
    /// Notes of a chord the music marks to be rolled (an arpeggio sign on the note or its chord), each time they're played: in
    /// Wait for me their keys follow one another instead of going down together.
    /// </summary>
    public IReadOnlySet<string> Rolled => NotesOf(Score.AllMarks.Where(m => m.Kind == MarkKind.Roll).Select(m => m.StartId).ToHashSet());

    // The run's notes a mark is on: those written with one of these ids, or in a chord with one.
    private HashSet<string> NotesOf(HashSet<string> marked) => Notes.Where(n => marked.Contains(n.WrittenId) || n.ChordId is { } chord && marked.Contains(SheetId(chord))).Select(n => n.Id).ToHashSet();

    /// <summary>A tick of the run in quarter notes from its start: the cursor's measure, which it's given the run's onsets in.</summary>
    public double QuarterOf(long tick) => (tick + PickupTicks) / (double)Ticks.Quarter;

    /// <summary>The note on the sheet a run's note is: one played again has its pass after the id ("n12~2").</summary>
    public static string SheetId(string id) => id.Split('~')[0];
}

/// <summary>
/// How a run went: In time's passage result (timing, notes a minute, kept going) or Wait for me's (right first time, wrong keys),
/// what was played, whether it was stopped before the end, and the bar it got to.
/// </summary>
public sealed record PlayOutcome(PlayMode Mode, PassageResult? InTime, WaitResult? Wait, IReadOnlyList<PlayedNote> Played, bool Stopped, int Bar)
{
    /// <summary>Any-key taps, including the opening bar's pulse when the rhythm drill asks for it.</summary>
    public RhythmResult? Rhythm { get; init; }

    // The second sounding group is the first destination. Waiting mode retains each note's first mistake.
    public bool? FirstLanding(string target, IReadOnlyList<ExpectedNote> notes)
    {
        if (target is not ("jump" or "jump-ladder" or "octave-jump" or "chord-jump") || Wait is not { StepNs.Count: >= 2 }) return null;
        var landing = notes.GroupBy(n => n.Tick).OrderBy(g => g.Key).Skip(1).FirstOrDefault();
        if (landing is null) return null;
        var marks = landing.Select(n => Marks.FirstOrDefault(m => m.Id == PlayMusic.SheetId(n.Id))).ToArray();
        return marks.Any(m => m is null) ? null : marks.All(m => m!.Kind == "right");
    }

    /// <summary>Round a loop, its first and last bars by number.</summary>
    public (int From, int To)? Loop { get; init; }

    /// <summary>
    /// Round a loop, each time round that was played to its end, in order. The run's result is then the last one's, in either
    /// mode: how the loop stood when it was left.
    /// </summary>
    public IReadOnlyList<PiecePass> Passes { get; init; } = [];

    /// <summary>In time: when a beat of the music sounded on the click's clock (beat 0 is bar 1's downbeat), for keeping a take.</summary>
    public Func<double, long>? TimeAt { get; init; }

    /// <summary>The marks it left on the music, as they show once it's over (round a loop, its last pass's).</summary>
    public IReadOnlyList<SheetMark> Marks { get; init; } = [];

    /// <summary>
    /// The keys the result is of: all that were played, or round a loop In time those of its last pass played to its end, for a
    /// screen with a measure of its own to take from them (a scale's evenness).
    /// </summary>
    public IReadOnlyList<PlayedNote> Judged { get; init; } = [];

    /// <summary>
    /// How many times the music was played to its end: once for a run that wasn't stopped, and round a loop, which only Stop
    /// ends, its passes. What a run counts as, and whether its result is of the music whole.
    /// </summary>
    public int TimesThrough => ExercisePasses > 0 ? ExercisePasses : Loop is null ? Stopped ? 0 : 1 : Passes.Count;

    /// <summary>Complete scales or arpeggios in a continuous performance with a shared tonic.</summary>
    public int ExercisePasses { get; init; }

    /// <summary>A run cut to go on from elsewhere (<see cref="PlayAlong.OnSlip"/>): whether a slip cut it, not the screen.</summary>
    public bool Slipped { get; init; }

    /// <summary>Round a loop, the time round a slip cut short: what was played of it, up to the slip, as a pass.</summary>
    public PiecePass? CutShort { get; init; }

    /// <summary>A go that slips cut and counted in again (<see cref="Go"/>): how many times. None for a run no slip stopped.</summary>
    public int Restarts { get; init; }

    /// <summary>
    /// A go that slips cut: what it played up to its first slip, scored as a run stopped there. What was read before anything
    /// stopped it, for a screen that measures that (Sight-read's level). Null for a run no slip stopped: the run itself.
    /// </summary>
    public PlayOutcome? FirstPart { get; init; }
}

/// <summary>
/// A go at a piece that slips cut and counted in again (Back a bar, Lock in, Start over) as one run: its parts, each up to a slip, and its end.
/// All its notes are scored together; round a loop it's its last time round, as a loop's run is, with every time round in order
/// (those a slip cut short too); and on the music each note shows the worst it was played.
/// </summary>
public static class Go
{
    public static PlayOutcome Join(IReadOnlyList<PlayOutcome> parts, PlayOutcome end)
    {
        if (parts.Count == 0) return end;

        var all = parts.Append(end).ToList();
        var loop = end.Loop ?? parts.LastOrDefault(p => p.Loop is not null)?.Loop;
        var results = all.Select(p => p.InTime).OfType<PassageResult>().ToList();
        var result = loop is not null ? all.LastOrDefault(p => p.InTime is not null)?.InTime : Joined(results);
        // Stopped before a key could be judged after a slip: the go ended at that slip.
        var ended = end is { InTime: null, Wait: null } ? parts[^1] : end;
        return end with
        {
            InTime = result, Played = [.. all.SelectMany(p => p.Played)], Stopped = ended.Stopped, Bar = ended.Bar, Loop = loop,
            Passes = [.. all.SelectMany(p => p.CutShort is { } cut ? [.. p.Passes, cut] : p.Passes)], Marks = Worst(all.SelectMany(p => p.Marks)),
            Judged = end.InTime is null ? ended.Judged : end.Judged, Slipped = false, CutShort = null,
            Restarts = parts.Count, FirstPart = parts[0],
        };
    }

    // The parts' results as one: every note, the keys extra, and their timing by how many notes each had.
    private static PassageResult? Joined(IReadOnlyList<PassageResult> results)
    {
        if (results.Count <= 1) return results.FirstOrDefault();

        var notes = results.Sum(r => r.Expected);
        double Mean(Func<PassageResult, double> of) => notes == 0 ? 0 : results.Sum(r => of(r) * r.Expected) / notes;
        var last = results[^1];
        return new PassageResult([.. results.SelectMany(r => r.Notes)], results.Sum(r => r.Extra), Mean(r => r.LeanMs), Mean(r => r.LeanPercent), Mean(r => r.SteadinessPercent),
            Mean(r => r.CorrectPerMinute), last.KeptGoing, null, Mean(r => r.RmsMs), results.SelectMany(r => r.ErrorsPerBar).GroupBy(e => e.Key).ToDictionary(g => g.Key, g => g.Sum(e => e.Value)),
            last.ChordSpreadMs)
        {
            Dynamics = [.. results.SelectMany(r => r.Dynamics)], Hairpins = [.. results.SelectMany(r => r.Hairpins)], Pedal = [.. results.SelectMany(r => r.Pedal)],
            ExtraPedal = [.. results.SelectMany(r => r.ExtraPedal).Distinct()], TouchVaries = results.Any(r => r.TouchVaries), Staves = last.Staves,
            UnmeasuredDynamics = results.Any(r => r.UnmeasuredDynamics), UnmeasuredPedal = results.Any(r => r.UnmeasuredPedal),
            HandsApartMs = last.HandsApartMs, HandsApartSdMs = last.HandsApartSdMs,
        };
    }

    // Each note's worst mark of the go: wrong, missed, a chord's notes apart, off the beat, then right; of two as bad, the later.
    private static List<SheetMark> Worst(IEnumerable<SheetMark> marks) => [.. marks.Select((m, i) => (Mark: m, At: i)).GroupBy(x => x.Mark.Id)
        .Select(g => g.OrderByDescending(x => Rank(x.Mark.Kind)).ThenByDescending(x => x.At).First().Mark)];

    private static int Rank(string kind) => kind switch { "wrong" => 4, "missed" => 3, "apart" => 2, "early" or "late" => 1, _ => 0 };
}

/// <summary>What went wrong in each bar of a run or a pass that had something wrong.</summary>
public static class Trouble
{
    /// <summary>From its notes' results, In time: wrong (and not put right at once), missed, off the beat (and ahead of it), let go early, and slips put right.</summary>
    public static IReadOnlyList<BarTrouble> Of(IEnumerable<NoteResult> notes) => [.. notes.GroupBy(n => n.Bar)
        .Select(g =>
        {
            var (wrong, missed) = (g.Count(n => n.Outcome == Outcome.Wrong && !n.Corrected), g.Count(n => n.Outcome == Outcome.Missed));
            var (off, early, slips) = (g.Count(n => n.Band == Band.Off), g.Count(n => n.LetGoEarly), g.Count(n => n.Corrected));
            return new BarTrouble(g.Key, wrong, missed, off, early, slips, Ahead: g.Count(n => n.Band == Band.Off && n.ErrorPercent < 0));
        })
        .Where(t => t.Weight > 0).OrderBy(t => t.Bar)];

    /// <summary>From the marks left on its notes, in Wait for me: wrong, and a chord played a key at a time; each note's bar by its id.</summary>
    public static IReadOnlyList<BarTrouble> Of(IEnumerable<SheetMark> marks, IReadOnlyDictionary<string, int> barOf) => [.. marks.Where(m => barOf.ContainsKey(m.Id)).GroupBy(m => barOf[m.Id])
        .Select(g =>
        {
            var (wrong, missed, apart) = (g.Count(m => m.Kind == "wrong"), g.Count(m => m.Kind == "missed"), g.Count(m => m.Kind == "apart"));
            return new BarTrouble(g.Key, wrong, missed, g.Count(m => m.Kind is "early" or "late"), 0, Apart: apart, Ahead: g.Count(m => m.Kind == "early"));
        })
        .Where(t => t.Weight > 0).OrderBy(t => t.Bar)];
}

/// <summary>
/// What an exercise was last played as, kept for each one ("exercise:{id}"): its key, the hands and the tempo, for a family
/// what's chosen of its variations ("interval=sixth;quick=2"), and whether it went through all its keys from that one. Played
/// in a routine of yours, it's this that's played, and kept.
/// </summary>
public sealed record ExerciseChoice(int Fifths, bool Minor, HandUse Hands, double Tempo)
{
    public bool BassOnly { get; init; }

    public string? Variation { get; init; }

    public bool Through { get; init; }
}
