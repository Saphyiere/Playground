using Prima.Core.Timing;

namespace Prima.Core.Music;

public enum Clef
{
    Treble,
    Bass,
}

public enum Articulation
{
    None,
    Staccato,
    Accent,
    Tenuto,
}

/// <summary>Where a printed note's sharp or flat comes from, or its natural: what a reader has to keep in mind to play it.</summary>
public enum Spelling
{
    /// <summary>A plain letter: no sharp or flat on it from anything.</summary>
    Plain,

    /// <summary>The key signature's sharp or flat.</summary>
    Signature,

    /// <summary>Its own sharp, flat or natural, printed in front of it.</summary>
    Written,

    /// <summary>One printed earlier in the bar on the same line or space, which lasts to the bar line.</summary>
    Carried,

    /// <summary>Held over a bar line by a tie (or kept by the file without being printed), so none is printed in this bar.</summary>
    Tied,
}

/// <summary>
/// One pitch of a note or chord, as it sounds: the key to play. Under an octave line it's printed an octave or two from there, at
/// <see cref="Written"/>. Its id is the one the sheet's SVG carries, so marks find it.
/// </summary>
public sealed record Tone(string Id, Spelled Pitch)
{
    /// <summary>Tied on to the same pitch in this voice's next note.</summary>
    public bool TieToNext { get; init; }

    /// <summary>The end of a tie from the note before: held, not played again.</summary>
    public bool TiedFromPrevious { get; init; }

    /// <summary>The finger, 1 (thumb) to 5, printed above or below; for technique only.</summary>
    public int? Finger { get; init; }

    /// <summary>The octave line it's under, as octaves it sounds above its printed note: 1 an 8va, 2 a 15ma, -1 an 8vb, -2 a 15mb.</summary>
    public int Ottava { get; init; }

    /// <summary>Where its sharp, flat or natural comes from, as a piece's file prints it (<see cref="MeiReader"/>); plain otherwise.</summary>
    public Spelling Spelling { get; init; }

    /// <summary>
    /// Not printed: a note the file hides (MEI's visible="false"), for its playback alone (a grace note or an ornament written out
    /// for the computer to play, a hidden voice's copy of a printed note). It isn't played, named or explained.
    /// </summary>
    public bool Hidden { get; init; }

    /// <summary>The note as printed, so its place on the staff: the pitch, moved back by the octave line it's under.</summary>
    public Spelled Written => Pitch with { Octave = Pitch.Octave - Ottava };
}

/// <summary>A run of notes under one tuplet number: <see cref="Actual"/> notes in the time of <see cref="Normal"/>, like 3 in 2.</summary>
public sealed record Tuplet(int Actual, int Normal);

/// <summary>Something in a voice, starting <see cref="Start"/> ticks into its bar and lasting <see cref="Length"/> (as it sounds).</summary>
public abstract record Event(int Start, int Length)
{
    /// <summary>Set on each event of a tuplet group; consecutive events with the same instance form the group.</summary>
    public Tuplet? Tuplet { get; init; }
}

/// <summary>A note, or a chord when it has more than one tone.</summary>
public sealed record Notes(string Id, int Start, int Length, IReadOnlyList<Tone> Tones) : Event(Start, Length)
{
    /// <summary>A grace note: printed small, before the beat, and not scored.</summary>
    public bool Grace { get; init; }

    public Articulation Articulation { get; init; }

    /// <summary>The tremolo it's printed in, if it is: struck again and again for its length, or in turn with another.</summary>
    public Tremolo? Tremolo { get; init; }
}

/// <summary>
/// A tremolo a note or chord is printed in: struck again and again for its length (MEI's bTrem), or one of two struck in turn
/// (fTrem), which share their time, each printed for the whole of it, as fast as its strokes say (the slashes through a stem or
/// the beams between the two: one eighths, two sixteenths, three thirty-seconds). It's played as written, its first strike on
/// its beat; the keys it strikes again until it ends are part of it (<see cref="ExpectedNote.TremoloKeys"/>).
/// </summary>
public sealed record Tremolo(TremoloKind Kind, int Strokes);

public enum TremoloKind
{
    /// <summary>A note or chord struck again and again.</summary>
    Repeated,

    /// <summary>The first of two struck in turn: struck on its beat, and the tremolo lasts its time and the second's.</summary>
    First,

    /// <summary>The second of two struck in turn: struck within the tremolo, not at a time of its own.</summary>
    Second,
}

public sealed record Rest(string Id, int Start, int Length) : Event(Start, Length)
{
    /// <summary>
    /// Takes the time without printing a rest: for a hand that's silent in a pickup, a drill item's empty staff, or a note read from
    /// a file with no key to play (a drum's).
    /// </summary>
    public bool Hidden { get; init; }
}

/// <summary>A clef change at this point in the voice.</summary>
public sealed record ClefChange(int Start, Clef Clef) : Event(Start, 0);

/// <summary>One line of events on a staff (1 treble, 2 bass); a staff can hold two, as layers.</summary>
public sealed record Voice(int Staff, IReadOnlyList<Event> Events, int Layer = 1);

/// <summary>A bar. Its length is the metre's unless it's a pickup. A new key or metre starts at it.</summary>
public sealed record Bar(int Number, IReadOnlyList<Voice> Voices)
{
    public int? Length { get; init; }

    public Key? NewKey { get; init; }

    public Meter? NewMeter { get; init; }

    /// <summary>A start-repeat sign before the bar.</summary>
    public bool RepeatStart { get; init; }

    /// <summary>An end-repeat sign after the bar.</summary>
    public bool RepeatEnd { get; init; }

    /// <summary>In a first or second ending: the times through the repeat that play the bar (none: every time).</summary>
    public IReadOnlyList<int> Endings { get; init; } = [];

    /// <summary>Marked Fine: where the music ends, played on from a D.C. or a D.S., though more is written after it.</summary>
    public bool Fine { get; init; }

    /// <summary>
    /// The tempo marks in it, in order: ticks into the bar, and the tempo each sets, in quarter notes a minute (a printed ♩. = 60 is
    /// 90). In time follows them, in proportion to the tempo set (<see cref="Score.RunBeats"/>).
    /// </summary>
    public IReadOnlyList<(int Start, double PerMinute)> Tempos { get; init; } = [];

    public string Id => $"m{Number}";
}

public enum MarkKind
{
    Dynamic,
    Slur,
    Crescendo,
    Diminuendo,
    PedalDown,
    PedalUp,
    /// <summary>An 8va line. The notes under it say so themselves (<see cref="Tone.Ottava"/> 1), so they're printed an octave below the pitch they sound.</summary>
    OctaveUp,
    Fermata,
    Trill,
    Mordent,
    /// <summary>Words above a note, like a drill's starting note's name.</summary>
    Text,
    /// <summary>A turn, read from a piece's file; Prima writes none.</summary>
    Turn,
    /// <summary>A chord to be rolled (an arpeggio sign): one for each chord or note the sign is on. Read from a piece's file; Prima writes none.</summary>
    Roll,
}

/// <summary>
/// A printed mark (dynamics, slurs, hairpins, pedal, 8va, ornaments), tied to notes by id: a note's own, or a chord's. A mark a
/// file places by the beat rather than on a note is tied to the note at or before that beat, <see cref="StartOffset"/> ticks
/// after it (and its end <see cref="EndOffset"/> after its end note), like a pedal lifted just before the next beat.
/// </summary>
public sealed record Mark(MarkKind Kind, string StartId, string? EndId = null, string? Text = null)
{
    public long StartOffset { get; init; }

    public long EndOffset { get; init; }
}

/// <summary>
/// A piece of music: a key and metre to start, bars of voices, and printed marks. A piano score has two staves, treble and bass;
/// a rhythm has one line. Bar numbers start at 1, or 0 for a pickup.
/// </summary>
public sealed record Score(Key Key, Meter Meter, IReadOnlyList<Bar> Bars)
{
    public string? Title { get; init; }

    /// <summary>Every end sign returns to the most recent explicit start, even if another end used it already.</summary>
    public bool SharedRepeatStart { get; init; }

    /// <summary>Whether the time signature is printed. Without one (drill items, the notes on You) there are no barlines or bar numbers either.</summary>
    public bool ShowMeter { get; init; } = true;

    /// <summary>A single-line rhythm staff instead of the grand staff.</summary>
    public bool RhythmOnly { get; init; }

    public IReadOnlyList<Mark> Marks { get; init; } = [];

    /// <summary>
    /// A piece's own marks, as read from its file (slurs, dynamics, hairpins, pedal, ornaments), for judging how it's played.
    /// They're kept apart from <see cref="Marks"/>, which the Library's grading and excerpt cuts read and which a file's marks
    /// have never been part of, so a piece's level and excerpts don't change with them. Verovio engraves them from the file.
    /// </summary>
    public IReadOnlyList<Mark> FileMarks { get; init; } = [];

    /// <summary>All the marks: the score's own and its file's.</summary>
    public IEnumerable<Mark> AllMarks => Marks.Concat(FileMarks);

    /// <summary>
    /// Where the file says which of its signature's two keys the music is in (MusicXML's mode, kept by Verovio on the key
    /// signature): the bars a key starts at, as indexes into <see cref="Bars"/>, 0 for the opening key. There the key's
    /// <see cref="Key.Minor"/> is the file's; anywhere else it's major until <see cref="KeyFinder"/> says.
    /// </summary>
    public IReadOnlyList<int> StatedModes { get; init; } = [];

    /// <summary>
    /// The clefs the file's staff definitions set, as indexes into <see cref="Bars"/>: each staff's at the start (0), where it isn't
    /// treble over bass (a left hand starting in the treble clef), and any a later one sets before a bar. A clef changed within a
    /// bar is that voice's <see cref="ClefChange"/>.
    /// </summary>
    public IReadOnlyList<(int Bar, int Staff, Clef Clef)> StaffClefs { get; init; } = [];

    /// <summary>
    /// The staves that print a key signature of their own, other than the score's (<see cref="Key"/> and the bars' <see
    /// cref="Bar.NewKey"/>, which are the top staff's): from a bar, as an index into <see cref="Bars"/>, that staff's own, or none
    /// where it prints the score's again. Bartók's first Bagatelle has four flats under four sharps. A staff's notes are read in
    /// the signature it prints.
    /// </summary>
    public IReadOnlyList<(int Bar, int Staff, Key? Key)> StaffKeys { get; init; } = [];

    /// <summary>The key signature a staff prints of its own at a bar (an index into <see cref="Bars"/>), or none where it prints the score's.</summary>
    public Key? StaffKey(int bar, int staff) => StaffKeys.LastOrDefault(k => k.Staff == staff && k.Bar <= bar).Key;

    /// <summary>
    /// Every note's tones, each with the clef it's printed in and its bar's index: a staff's clef from the start (<see
    /// cref="StaffClefs"/>, else treble over bass) changed by its staff definitions and by any clef change at or before the note,
    /// in any of the staff's voices.
    /// </summary>
    public IEnumerable<(int Bar, int Staff, Notes Notes, Tone Tone, Clef Clef)> TonesWithClefs()
    {
        var clefs = new Dictionary<int, Clef> { [1] = Clef.Treble, [2] = Clef.Bass };
        for (var i = 0; i < Bars.Count; i++)
        {
            foreach (var set in StaffClefs.Where(c => c.Bar == i)) clefs[set.Staff] = set.Clef;
            var bar = Bars[i];
            var changes = bar.Voices.SelectMany(v => v.Events.OfType<ClefChange>().Select(c => (v.Staff, c.Start, c.Clef))).ToList();
            foreach (var voice in bar.Voices)
            {
                var open = clefs.GetValueOrDefault(voice.Staff, voice.Staff == 1 ? Clef.Treble : Clef.Bass);
                foreach (var notes in voice.Events.OfType<Notes>())
                {
                    var at = changes.Where(c => c.Staff == voice.Staff && c.Start <= notes.Start).OrderBy(c => c.Start).Select(c => (Clef?)c.Clef).LastOrDefault() ?? open;
                    foreach (var tone in notes.Tones) yield return (i, voice.Staff, notes, tone, at);
                }
            }
            // The bar's last change on each staff carries on into the next bar.
            foreach (var staff in changes.Select(c => c.Staff).Distinct()) clefs[staff] = changes.Where(c => c.Staff == staff).MaxBy(c => c.Start).Clef;
        }
    }

    /// <summary>The metre in force at each bar, in order.</summary>
    public IEnumerable<(Bar Bar, Key Key, Meter Meter)> WithSignatures()
    {
        var (key, meter) = (Key, Meter);
        foreach (var bar in Bars)
        {
            (key, meter) = (bar.NewKey ?? key, bar.NewMeter ?? meter);
            yield return (bar, key, meter);
        }
    }

    /// <summary>Each bar and when it starts, in ticks from the downbeat of the first full bar, so a pickup starts before 0.</summary>
    public IEnumerable<(Bar Bar, long Start)> BarStarts()
    {
        var start = 0L;
        var first = true;
        foreach (var (bar, _, meter) in WithSignatures())
        {
            var length = bar.Length ?? meter.BarTicks;
            if (first && length < meter.BarTicks) start = -length;
            first = false;
            yield return (bar, start);
            start += length;
        }
    }

    /// <summary>
    /// The notes to play, in order: one per tone that starts sounding (a tie's later notes and grace notes aren't played again,
    /// nor the second of a tremolo's two, which its first stands for, nor a note the file hides), timed in ticks from the downbeat
    /// of the first full bar, so a pickup's notes come before 0. Two voices' notes on one key at one moment (or both hands') are
    /// each here: one key struck answers them all (<see cref="Scoring.PassageScorer"/>).
    /// </summary>
    public IReadOnlyList<ExpectedNote> Expected()
    {
        var notes = new List<ExpectedNote>();
        // Where each note and chord is, for the slurs: the notes under one are those of its voice from its first note to its last.
        var places = new Dictionary<string, (int Staff, int Layer, long Tick)>();
        foreach (var (bar, barStart) in BarStarts())
        {
            foreach (var voice in bar.Voices)
            {
                foreach (var n in voice.Events.OfType<Notes>().Where(n => !n.Grace))
                {
                    places[n.Id] = (voice.Staff, voice.Layer, barStart + n.Start);
                    foreach (var t in n.Tones) places[t.Id] = (voice.Staff, voice.Layer, barStart + n.Start);
                }
            }
        }
        var slurs = AllMarks.Where(m => m.Kind == MarkKind.Slur && m.EndId is not null && places.ContainsKey(m.StartId) && places.ContainsKey(m.EndId))
            .Select(m => (m.StartId, Voice: (places[m.StartId].Staff, places[m.StartId].Layer), From: places[m.StartId].Tick + m.StartOffset, To: places[m.EndId!].Tick + m.EndOffset)).ToList();
        // The last note under a slur, a quarter or shorter, is lifted to end it: a note's id or its chord's.
        var slurEnds = AllMarks.Where(m => m.Kind == MarkKind.Slur && m.EndId is not null).Select(m => m.EndId!).ToHashSet();
        foreach (var (bar, barStart) in BarStarts())
        {
            foreach (var voice in bar.Voices)
            {
                var struck = voice.Events.OfType<Notes>().Where(n => !n.Grace).ToList();
                for (var i = 0; i < struck.Count; i++)
                {
                    var notesEvent = struck[i];
                    // The second of a tremolo's two is struck within it, not at a time of its own: the first stands for both, for
                    // the whole of their time, its keys and the second's struck again until it ends.
                    if (notesEvent.Tremolo?.Kind == TremoloKind.Second) continue;
                    var turn = notesEvent.Tremolo?.Kind == TremoloKind.First && i + 1 < struck.Count && struck[i + 1].Tremolo?.Kind == TremoloKind.Second ? struck[i + 1] : null;
                    IReadOnlyList<int> tremoloKeys = notesEvent.Tremolo is null ? [] : [.. notesEvent.Tones.Concat(turn?.Tones ?? []).Where(t => !t.Hidden).Select(t => t.Pitch.Midi).Distinct()];
                    var tick = barStart + notesEvent.Start;
                    var slur = slurs.FirstOrDefault(s => s.Voice == (voice.Staff, voice.Layer) && s.From <= tick && tick <= s.To).StartId;
                    foreach (var tone in notesEvent.Tones.Where(t => !t.TiedFromPrevious && !t.Hidden))
                    {
                        // A tied note sounds for all its tied notes together.
                        var sounding = notesEvent.Length + (turn?.Length ?? 0) + (tone.TieToNext ? TiedLength(bar, voice, notesEvent, tone) : 0);
                        notes.Add(new ExpectedNote(tone.Id, tone.Pitch.Midi, bar.Number, voice.Staff, tick, sounding, notesEvent.Tones.Count > 1 ? notesEvent.Id : null)
                        {
                            Lifted = notesEvent.Articulation == Articulation.Staccato || notesEvent.Length <= Ticks.Quarter && (slurEnds.Contains(tone.Id) || slurEnds.Contains(notesEvent.Id)),
                            Articulation = notesEvent.Articulation,
                            Slur = slur,
                            Finger = tone.Finger,
                            TremoloKeys = tremoloKeys,
                        });
                    }
                }
            }
        }
        return notes.OrderBy(n => n.Tick).ThenBy(n => n.Midi).ToList();

        int TiedLength(Bar bar, Voice voice, Notes from, Tone tone)
        {
            // Follows the tie through this voice's later notes, into later bars on the same staff and layer.
            var total = 0;
            var pitch = tone.Pitch.Midi;
            var following = Bars.SkipWhile(b => b != bar).SelectMany(b => b.Voices.Where(v => v.Staff == voice.Staff && v.Layer == voice.Layer).SelectMany(v => v.Events.OfType<Notes>().Where(n => b != bar || n.Start > from.Start)));
            foreach (var next in following)
            {
                var held = next.Tones.FirstOrDefault(t => t.TiedFromPrevious && t.Pitch.Midi == pitch);
                if (held is null) break;

                total += next.Length;
                if (!held.TieToNext) break;
            }
            return total;
        }
    }

    /// <summary>
    /// The bars in the order they're played from bar index <paramref name="from"/> on (indexes into <see cref="Bars"/>): each
    /// repeat twice, back to its start-repeat sign or, without one, the bar after the last repeat (or the beginning), the second
    /// time by its second ending. From the middle of a repeat it goes back to that repeat's start. D.C. and D.S. aren't followed.
    /// </summary>
    public IReadOnlyList<int> PlayOrder(int from = 0)
    {
        if (SharedRepeatStart) return SignOrder(from);
        var order = new List<int>();
        var taken = new HashSet<int>();
        var back = 0;
        for (var j = 0; j < from; j++) back = Bars[j].RepeatEnd ? j + 1 : Bars[j].RepeatStart ? j : back;
        if (from < Bars.Count && Bars[from].RepeatStart) back = from;
        var pass = from < Bars.Count && Bars[from].Endings.Count > 0 ? Bars[from].Endings.Min() : 1;
        for (var i = from; i < Bars.Count; i++)
        {
            var bar = Bars[i];
            if (bar.Endings.Count > 0 && !bar.Endings.Contains(pass)) continue;
            if (bar.RepeatStart && pass == 1) back = i;
            order.Add(i);
            if (bar.RepeatEnd && taken.Add(i))
            {
                (i, pass) = (back - 1, 2);
                continue;
            }
            // A repeat done: the next goes back no further than the bar after it.
            var lastEnding = bar.Endings.Count > 0 && (i + 1 == Bars.Count || Bars[i + 1].Endings.Count == 0);
            if (bar.RepeatEnd || (pass > 1 && lastEnding)) (back, pass) = (i + 1, 1);
        }
        return order;
    }

    public IReadOnlyList<int> SignOrder(int from = 0)
    {
        var order = new List<int>();
        var start = 0;
        for (var i = 0; i < Bars.Count; i++)
        {
            if (Bars[i].RepeatStart) start = i;
            if (i < from) continue;
            order.Add(i);
            if (Bars[i].RepeatEnd) order.AddRange(Enumerable.Range(start, i - start + 1));
        }
        return order;
    }

    /// <summary>
    /// One time round a loop of bars <paramref name="first"/> to <paramref name="last"/> (indexes into <see cref="Bars"/>): the
    /// stretch of the piece's own order (<see cref="PlayOrder"/>) from a time bar <paramref name="first"/> is played to a time
    /// bar <paramref name="last"/> is that never leaves the loop, the longest there is. So a repeat with both its signs inside
    /// the loop is played, its endings in turn, as the piece plays it; one the loop cuts through isn't, and goes as it does the
    /// last time through. Where no such stretch is (a loop from a first ending into the second), the bars as written.
    /// </summary>
    public IReadOnlyList<int> LoopOrder(int first, int last)
    {
        var played = PlayOrder();
        var (from, count) = (-1, 0);
        for (var i = 0; i < played.Count; i++)
        {
            if (played[i] != first) continue;
            for (var j = i; j < played.Count && played[j] >= first && played[j] <= last; j++)
            {
                if (played[j] == last && j - i + 1 > count) (from, count) = (i, j - i + 1);
            }
        }
        return from < 0 ? [.. Enumerable.Range(first, Math.Max(0, last - first + 1))] : [.. played.Skip(from).Take(count)];
    }

    /// <summary>
    /// The same music with repeat signs round bars <paramref name="first"/> to <paramref name="last"/> (indexes into
    /// <see cref="Bars"/>): what a stretch played round and round is printed as.
    /// </summary>
    public Score WithRepeat(int first, int last) =>
        this with { Bars = [.. Bars.Select((bar, i) => i == first || i == last ? bar with { RepeatStart = bar.RepeatStart || i == first, RepeatEnd = bar.RepeatEnd || i == last } : bar)] };

    /// <summary>
    /// Scores one after another as one: their bars numbered on from 1, a new key or metre starting where a part's differs from
    /// the one before, and every id given its part's place ("k2r0" for the third part's "r0"; the first part's are kept), its
    /// marks with it, so no two things share one. A part's own repeat signs stay where they are. A part is written from the
    /// staves' own clefs (treble over bass): where the part before left a staff in the other one, its own clef comes back at
    /// the end of that part's last bar, before the bar line, as a clef change is printed.
    /// </summary>
    public static Score Join(IReadOnlyList<Score> parts)
    {
        var bars = new List<Bar>();
        var marks = new List<Mark>();
        var (key, meter) = (parts[0].Key, parts[0].Meter);
        // The clef each staff has been left in.
        var clefs = new Dictionary<int, Clef>();
        static Clef Own(int staff) => staff == 1 ? Clef.Treble : Clef.Bass;
        for (var p = 0; p < parts.Count; p++)
        {
            var part = p;
            string Id(string id) => part == 0 ? id : $"k{part}{id}";
            var opening = true;
            foreach (var (bar, barKey, barMeter) in parts[p].WithSignatures())
            {
                List<Voice> voices = [.. bar.Voices.Select(v => v with
                {
                    Events = [.. v.Events.Select(e => e switch
                    {
                        Notes n => n with { Id = Id(n.Id), Tones = [.. n.Tones.Select(t => t with { Id = Id(t.Id) })] },
                        Rest r => r with { Id = Id(r.Id) },
                        _ => e,
                    })],
                })];
                if (opening && bars.Count > 0 && !parts[p].RhythmOnly)
                {
                    // The staves this part needs back in their own clef: those left in the other one, unless it opens with a clef itself.
                    var back = voices.Where(v => v.Layer == 1 && clefs.GetValueOrDefault(v.Staff, Own(v.Staff)) != Own(v.Staff) && v.Events.FirstOrDefault() is not ClefChange { Start: 0 }).Select(v => v.Staff).ToHashSet();
                    if (back.Count > 0)
                    {
                        bars[^1] = bars[^1] with { Voices = [.. bars[^1].Voices.Select(v => v.Layer == 1 && back.Contains(v.Staff) ? v with { Events = [.. v.Events, new ClefChange(v.Events.Sum(e => e.Length), Own(v.Staff))] } : v)] };
                        foreach (var staff in back) clefs[staff] = Own(staff);
                    }
                }
                foreach (var (staff, change) in voices.SelectMany(v => v.Events.OfType<ClefChange>().Select(c => (v.Staff, c)))) clefs[staff] = change.Clef;
                opening = false;
                // The signature is what's printed: a minor key after its relative major changes nothing on the staff.
                bars.Add(bar with { Number = bars.Count + 1, Voices = voices, NewKey = barKey.Fifths != key.Fifths ? barKey : null, NewMeter = barMeter != meter ? barMeter : null });
                (key, meter) = (barKey, barMeter);
            }
            marks.AddRange(parts[p].Marks.Select(m => m with { StartId = Id(m.StartId), EndId = m.EndId is null ? null : Id(m.EndId) }));
        }
        return parts[0] with { Bars = bars, Marks = marks, FileMarks = [] };
    }

    /// <summary>
    /// The notes to play through bars in an order (<see cref="PlayOrder"/>'s, or a loop's): each bar's notes timed on from the bar
    /// before, so the music's own ticks hold until the first jump; a note played again has its pass after its id ("n12~2").
    /// </summary>
    public IReadOnlyList<ExpectedNote> Performed(IReadOnlyList<int> order)
    {
        var starts = BarStarts().ToList();
        var byBar = Expected().ToLookup(n => n.Bar);
        var notes = new List<ExpectedNote>();
        var passes = new Dictionary<int, int>();
        foreach (var (index, at, _) in BarTimes(order))
        {
            var (bar, written) = starts[index];
            var pass = passes[index] = passes.GetValueOrDefault(index) + 1;
            var shift = at - written;
            string Again(string id) => pass == 1 ? id : $"{id}~{pass}";
            foreach (var n in byBar[bar.Number]) notes.Add(n with { Id = Again(n.Id), Tick = n.Tick + shift, ChordId = n.ChordId is { } c ? Again(c) : null, Slur = n.Slur is { } sl ? Again(sl) : null });
        }
        return notes;
    }

    /// <summary>
    /// When each bar of an order (<see cref="PlayOrder"/>'s, or a loop's) is played: its place in the score, the tick it starts at
    /// and its length, each bar timed on from the one before, the first at its written tick. A bar with nothing to play has its
    /// time all the same, which <see cref="Performed"/>'s notes can't say.
    /// </summary>
    public IReadOnlyList<(int Index, long Start, long Length)> BarTimes(IReadOnlyList<int> order)
    {
        var starts = BarStarts().ToList();
        var lengths = WithSignatures().Select(w => (long)(w.Bar.Length ?? w.Meter.BarTicks)).ToList();
        var times = new List<(int, long, long)>();
        var at = order.Count > 0 ? starts[order[0]].Start : 0;
        foreach (var index in order)
        {
            times.Add((index, at, lengths[index]));
            at += lengths[index];
        }
        return times;
    }

    /// <summary>
    /// The tempo marks in written order: each bar's place in <see cref="Bars"/>, the tick it's at, from the start of the beat it's in
    /// (a click changes from one beat to the next), and its quarter notes a minute; of two on one beat, the later.
    /// </summary>
    public IReadOnlyList<(int Index, long Tick, double PerMinute)> TempoChanges()
    {
        var changes = new List<(int Index, long Tick, double PerMinute)>();
        var index = 0;
        foreach (var (bar, _, meter) in WithSignatures())
        {
            foreach (var (start, perMinute) in bar.Tempos)
            {
                var tick = start / meter.BeatTicks * (long)meter.BeatTicks;
                if (changes.Count > 0 && changes[^1].Index == index && changes[^1].Tick == tick) changes[^1] = (index, tick, perMinute);
                else changes.Add((index, tick, perMinute));
            }
            index++;
        }
        return changes;
    }

    /// <summary>
    /// The tempo the score goes at most, in quarter notes a minute: the one in force over the most of its ticks (before its first
    /// mark, the first), the first of equals. Null when it marks none.
    /// </summary>
    public double? MainTempo()
    {
        var changes = TempoChanges();
        if (changes.Count == 0) return null;

        var ticks = new Dictionary<double, long>();
        var (next, current) = (0, changes[0].PerMinute);
        var index = 0;
        foreach (var (bar, _, meter) in WithSignatures())
        {
            var at = 0L;
            for (; next < changes.Count && changes[next].Index == index; next++)
            {
                ticks[current] = ticks.GetValueOrDefault(current) + changes[next].Tick - at;
                (at, current) = (changes[next].Tick, changes[next].PerMinute);
            }
            ticks[current] = ticks.GetValueOrDefault(current) + (bar.Length ?? meter.BarTicks) - at;
            index++;
        }
        return ticks.MaxBy(t => t.Value).Key;
    }

    /// <summary>
    /// The beats of a run through bars in an order (<see cref="PlayOrder"/>'s, or a loop's) from <paramref name="fromTick"/>, its beat
    /// 0, on: each bar's by the metre in force there, the first of a bar accented, each as long as the tempo there says. An upbeat
    /// (a short bar opening the music, or making a whole bar with the one before it, as after a repeat sign) has its beats counted
    /// back from the next downbeat, and none accented. That's <paramref name="beatsPerMinute"/> of the first metre's beats where the
    /// score goes at its main tempo (<see cref="MainTempo"/>), and in proportion where it marks another: ♩ = 60 where it mostly goes
    /// at ♩ = 120 is half as fast. A bar played again has its own tempo again. Where a beat is and how many it lasts are in the
    /// run's beats, the first metre's, from its beat 0.
    /// </summary>
    public IReadOnlyList<ClickBeat> RunBeats(IReadOnlyList<int> order, long fromTick, double beatsPerMinute)
    {
        var meters = WithSignatures().Select(w => w.Meter).ToList();
        var lengths = WithSignatures().Select(w => (long)(w.Bar.Length ?? w.Meter.BarTicks)).ToList();
        var changes = TempoChanges();
        var main = MainTempo();
        var tickNs = 60e9 / (beatsPerMinute * Meter.BeatTicks);
        var beats = new List<ClickBeat>();
        foreach (var (index, start, length) in BarTimes(order))
        {
            var beat = meters[index].BeatTicks;
            // An upbeat's first beat is what's left of one; any other bar's last is.
            var upbeat = Bars[index].Length is { } part && (index == 0 || lengths[index - 1] + part == meters[index].BarTicks);
            var phase = upbeat ? length % beat : 0;
            for (var s = phase > 0 ? phase - beat : 0L; s < length; s += beat)
            {
                var (from, to) = (Math.Max(0, s), Math.Min(length, s + beat));
                if (start + from < fromTick) continue;

                // The tempo in force: the last mark at or before the beat, or before the first, the first.
                var inForce = changes.LastOrDefault(c => c.Index < index || c.Index == index && c.Tick <= from, changes.FirstOrDefault());
                var ns = (to - from) * tickNs * (main is { } m ? m / inForce.PerMinute : 1);
                var at = (start + from - fromTick) / (double)Meter.BeatTicks;
                beats.Add(new ClickBeat(at, (to - from) / (double)Meter.BeatTicks, ns, s == 0 && !upbeat));
            }
        }
        return beats;
    }

    /// <summary>
    /// Bars <paramref name="first"/> to <paramref name="last"/> as music of their own, keeping their numbers as a printed excerpt
    /// does: the key, metre and clefs in force at the first bar, ties into and out of it dropped so their notes are played, and the
    /// marks on it, with spans that run in or out cut at its edges.
    /// </summary>
    public Score Excerpt(int first, int last)
    {
        var taken = WithSignatures().Where(s => s.Bar.Number >= first && s.Bar.Number <= last).ToList();
        if (taken.Count == 0) throw new ArgumentOutOfRangeException(nameof(first), $"No bars from {first} to {last}.");

        // Each staff's clef at the start is the last change before it; the grand staff starts treble over bass.
        var clefs = new Dictionary<int, Clef>();
        foreach (var (staff, clef) in Bars.Where(b => b.Number < first).SelectMany(b => b.Voices.SelectMany(v => v.Events.OfType<ClefChange>().Select(c => (v.Staff, c.Clef))))) clefs[staff] = clef;

        var bars = taken.Select((s, i) => new Bar(s.Bar.Number, [.. s.Bar.Voices.Select(v =>
        {
            List<Event> events = [.. v.Events.Select(e => e is Notes n ? n with { Tones = [.. n.Tones.Select(t => t with { TiedFromPrevious = t.TiedFromPrevious && i > 0, TieToNext = t.TieToNext && i < taken.Count - 1 })] } : e)];
            var inForce = clefs.TryGetValue(v.Staff, out var clef) ? clef : v.Staff == 1 ? Clef.Treble : Clef.Bass;
            if (i == 0 && v.Layer == 1 && !RhythmOnly && inForce != (v.Staff == 1 ? Clef.Treble : Clef.Bass) && events.FirstOrDefault() is not ClefChange { Start: 0 }) events.Insert(0, new ClefChange(0, inForce));
            return v with { Events = events };
        })]) { Length = s.Bar.Length, NewKey = i == 0 ? null : s.Bar.NewKey, NewMeter = i == 0 ? null : s.Bar.NewMeter, Tempos = s.Bar.Tempos }).ToList();

        // Where every note (and each of a chord's tones) is: its bar, its start, its staff, and its event's id.
        var places = new Dictionary<string, (int Bar, int Start, int Staff, string Id)>();
        foreach (var bar in Bars)
        {
            foreach (var voice in bar.Voices)
            {
                foreach (var n in voice.Events.OfType<Notes>())
                {
                    places[n.Id] = (bar.Number, n.Start, voice.Staff, n.Id);
                    foreach (var t in n.Tones) places[t.Id] = (bar.Number, n.Start, voice.Staff, n.Id);
                }
            }
        }

        string? Edge(int barNumber, int staff, bool start)
        {
            var bar = Bars.First(b => b.Number == barNumber);
            var notes = bar.Voices.OrderBy(v => v.Staff != staff).SelectMany(v => v.Events.OfType<Notes>().Where(n => !n.Grace).Select(n => (v.Staff, n))).ToList();
            var onStaff = notes.Where(p => p.Staff == staff).Select(p => p.n).ToList();
            var pool = onStaff.Count > 0 ? onStaff : notes.Select(p => p.n).ToList();
            // The id the sheet carries: a single note's tone, or a chord's.
            var edge = pool.Count == 0 ? null : start ? pool.MinBy(n => n.Start) : pool.MaxBy(n => n.Start);
            return edge is null ? null : edge.Tones.Count == 1 ? edge.Tones[0].Id : edge.Id;
        }

        var (firstBar, lastBar) = (taken[0].Bar.Number, taken[^1].Bar.Number);
        // What the staves' definitions set, and where the file states a key's mode, as from the excerpt's first bar.
        var at = Bars.ToList().FindIndex(b => b.Number >= first && b.Number <= last);
        var keyFrom = Enumerable.Range(0, at + 1).Last(i => i == 0 || Bars[i].NewKey is not null);
        return this with
        {
            Key = taken[0].Key,
            Meter = taken[0].Meter,
            Bars = bars,
            Marks = Within(Marks),
            FileMarks = Within(FileMarks),
            StaffClefs = From(StaffClefs),
            StaffKeys = From(StaffKeys),
            StatedModes = [.. StatedModes.Contains(keyFrom) ? [0] : Array.Empty<int>(), .. StatedModes.Where(i => i > at && i < at + taken.Count).Select(i => i - at)],
        };

        // Each staff's setting in force at the first bar, then those set within the excerpt, by its own bars.
        List<(int Bar, int Staff, T Set)> From<T>(IReadOnlyList<(int Bar, int Staff, T Set)> sets) =>
            [.. sets.Where(s => s.Bar <= at).GroupBy(s => s.Staff).Select(g => (0, g.Key, g.Last().Set)), .. sets.Where(s => s.Bar > at && s.Bar < at + taken.Count).Select(s => (s.Bar - at, s.Staff, s.Set))];

        // The marks on these bars; a span that runs in or out is cut at their edges, from or to the edge's note.
        List<Mark> Within(IEnumerable<Mark> source)
        {
            var kept = new List<Mark>();
            foreach (var mark in source)
            {
                if (!places.TryGetValue(mark.StartId, out var from)) continue;
                if (mark.EndId is null)
                {
                    if (from.Bar >= firstBar && from.Bar <= lastBar) kept.Add(mark);
                    continue;
                }

                if (!places.TryGetValue(mark.EndId, out var to) || to.Bar < firstBar || from.Bar > lastBar) continue;

                var startId = from.Bar >= firstBar ? mark.StartId : Edge(firstBar, from.Staff, start: true);
                var endId = to.Bar <= lastBar ? mark.EndId : Edge(lastBar, to.Staff, start: false);
                if (startId is null || endId is null || startId == endId && mark.Kind != MarkKind.OctaveUp) continue;

                kept.Add(mark with { StartId = startId, EndId = endId, StartOffset = startId == mark.StartId ? mark.StartOffset : 0, EndOffset = endId == mark.EndId ? mark.EndOffset : 0 });
            }
            return kept;
        }
    }
}

/// <summary>
/// A note to be played: the sheet's id for it, the key, its bar and staff, when it starts in ticks from the first full bar's
/// downbeat, how long it sounds, and the chord it's part of.
/// </summary>
public sealed record ExpectedNote(string Id, int Midi, int Bar, int Staff, long Tick, int Length, string? ChordId)
{
    /// <summary>
    /// Let go early by design, so how long it's held isn't judged: a staccato note, or the last under a slur when it's a quarter or
    /// shorter, which is lifted to end the slur. A longer note ending a phrase is held to its end.
    /// </summary>
    public bool Lifted { get; init; }

    /// <summary>What its articulation asks: short (staccato), a stress (an accent), or held its whole length (tenuto).</summary>
    public Articulation Articulation { get; init; }

    /// <summary>How long the piano holds it when Prima plays it (Listen, a part played along): a staccato note half its length.</summary>
    public int Sounds => Articulation == Articulation.Staccato ? Length / 2 : Length;

    /// <summary>The slur it's under, by the id of the slur's first note (a pass's own, played again), so its notes are joined.</summary>
    public string? Slur { get; init; }

    /// <summary>The finger printed on it, 1 (thumb) to 5: an exercise's and a drill's notes have them, a piece's mostly not.</summary>
    public int? Finger { get; init; }

    /// <summary>
    /// The keys of a tremolo it starts (its own, and those of the second of two struck in turn), which are struck again until the
    /// tremolo ends, its <see cref="Length"/>: those strikes are part of it, neither slips nor extra, and how long it's held isn't
    /// judged. None for a note in no tremolo.
    /// </summary>
    public IReadOnlyList<int> TremoloKeys { get; init; } = [];

    /// <summary>Its id as written, without the pass a repeat adds to it ("n12" for "n12~2").</summary>
    public string WrittenId => Id.Split('~')[0];

    /// <summary>Which time through a repeat it's played: "" the first, "~2" the second.</summary>
    public string Pass => Id.Contains('~') ? Id[Id.IndexOf('~')..] : "";
}
