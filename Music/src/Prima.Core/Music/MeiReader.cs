using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Prima.Core.Music;

/// <summary>
/// Reads MEI into a score: Prima's own (from <see cref="MeiWriter"/>) and the MEI Verovio makes from an imported MusicXML,
/// Humdrum or ABC file, keeping every id. It reads bars in written order with their repeat signs and endings (which
/// <see cref="Score.PlayOrder"/> follows), staves and layers, notes, chords and rests through beams, tuplets, grace groups and
/// tremolos (<see cref="Tremolo"/>), durations by value or by ticks, ties (as attributes or tie elements), accidentals as written
/// or implied (by the key signature the note's staff prints, by an earlier one in the bar, or marked as gestural), and key,
/// metre and clef changes, a key's mode where the file says it (<see cref="Score.StatedModes"/>), and a staff's own key
/// signature (<see cref="Score.StaffKeys"/>). A note under an 8va, 15ma or 8vb line is read at the octave it sounds (its
/// oct.ges, which Verovio writes from MusicXML), keeping the one it's printed in as the tone's <see cref="Tone.Ottava"/>; the
/// line itself Verovio engraves. A note without a pitch, like a drum part's, isn't played: it takes its time as an unseen rest,
/// and the drum part's own marks aren't read. A piece's slurs, dynamics, hairpins, pedal marks and ornaments are read as its
/// <see cref="Score.FileMarks"/>, for judging how it's played; Verovio engraves them from the MEI itself.
/// </summary>
public static class MeiReader
{
    private static readonly XNamespace Mei = "http://www.music-encoding.org/ns/mei";
    private static readonly XNamespace Xml = "http://www.w3.org/XML/1998/namespace";

    public static Score Read(string mei)
    {
        var document = XDocument.Parse(mei);
        var score = document.Descendants(Mei + "score").First();
        var title = document.Descendants(Mei + "title").FirstOrDefault()?.Value.Trim();
        var firstDef = score.Element(Mei + "scoreDef");
        // The score's key is its definition's own, or else its top staff's.
        var topStaff = (int?)firstDef?.Descendants(Mei + "staffDef").FirstOrDefault()?.Attribute("n") ?? 1;
        var opening = ReadKey(firstDef, topStaff, opening: true);
        var key = opening?.Key ?? new Key(0);
        // Each staff's notes are read in the key signature it prints, as Verovio engraves it and MeiTranspose moves it: its own,
        // where its staff definition gives one, or else the one the score's definition gives every staff, or none. That can be
        // another than the score's: Bartók's first Bagatelle has four flats under four sharps, and one Ave Maria's left hand
        // has no signature, its flats written out, under two flats.
        var staffNumbers = firstDef?.Descendants(Mei + "staffDef").Select(s => (int?)s.Attribute("n")).OfType<int>().ToHashSet() ?? [];
        Key? everyStaff = KeyIn(firstDef)?.Key;
        var ownKeys = new Dictionary<int, Key>();
        foreach (var (staff, own) in StaffKeys(firstDef)) ownKeys[staff] = own;
        // Where a staff's signature differs from the score's, from which bar, and none where it's the score's again.
        var staffKeys = new List<(int Bar, int Staff, Key? Key)>();
        var differing = new Dictionary<int, Key?>();
        var meter = ReadMeter(firstDef) ?? new Meter(4, 4);
        var ppq = Ppq(firstDef) ?? 0;
        var (startKey, startMeter) = (key, meter);
        // The bars whose key's mode the file states (MusicXML's <mode>, which Verovio keeps on the key signature).
        var stated = new List<int>();
        if (opening is { Stated: true }) stated.Add(0);
        // The clefs staff definitions set: at the start where a staff isn't treble over bass, and before any later bar.
        var staffClefs = StaffClefs(firstDef).Where(c => c.Clef != (c.Staff == 1 ? Clef.Treble : Clef.Bass)).Select(c => (0, c.Staff, c.Clef)).ToList();
        var staffCount = firstDef?.Descendants(Mei + "staffDef").Count() ?? 2;

        // Tie elements sit in the bar where the tie starts, so they're gathered from the whole score first.
        var tied = score.Descendants(Mei + "tie").Select(t => (Start: Id((string?)t.Attribute("startid")), End: Id((string?)t.Attribute("endid")))).ToList();
        var fingers = new Dictionary<string, int>();
        foreach (var fing in score.Descendants(Mei + "fing"))
        {
            if (fing.Attribute("startid") is { } target && int.TryParse(fing.Value.Trim(), out var finger) && finger is >= 1 and <= 5)
                fingers.TryAdd(Id(target.Value), finger);
        }
        var bars = new List<Bar>();
        // Each bar's metre, and the marks the bars hold beside their staves (slurs, dynamics, pedal…), placed once all are read.
        var meters = new List<Meter>();
        var controls = new List<(int Bar, XElement Mark)>();
        // The staves with notes that have no pitch: a drum part's.
        var unpitched = new HashSet<int>();
        Key? newKey = null;
        var newStated = false;
        Meter? newMeter = null;
        var number = 0;
        var startsNext = false;
        foreach (var element in score.Descendants().Where(e => e.Name == Mei + "measure" || (e.Name == Mei + "scoreDef" && e != firstDef)))
        {
            if (element.Name == Mei + "scoreDef")
            {
                staffClefs.AddRange(StaffClefs(element).Select(c => (bars.Count, c.Staff, c.Clef)));
                if (ReadKey(element, topStaff) is { } k) (newKey, key, newStated) = (k.Key, k.Key, k.Stated);
                // A key for the whole score is every staff's, but where a staff gives its own with it.
                if (KeyIn(element) is { } all)
                {
                    everyStaff = all.Key;
                    ownKeys.Clear();
                }
                foreach (var (staff, own) in StaffKeys(element)) ownKeys[staff] = own;
                staffNumbers.UnionWith(element.Descendants(Mei + "staffDef").Select(s => (int?)s.Attribute("n")).OfType<int>());
                if (ReadMeter(element) is { } m) newMeter = meter = m;
                ppq = Ppq(element) ?? ppq;
                continue;
            }

            foreach (var staff in staffNumbers)
            {
                var printed = ownKeys.TryGetValue(staff, out var own) ? own : everyStaff ?? new Key(0);
                Key? apart = printed.Fifths != key.Fifths ? printed : null;
                if (apart?.Fifths == differing.GetValueOrDefault(staff)?.Fifths) continue;
                staffKeys.Add((bars.Count, staff, apart));
                differing[staff] = apart;
            }

            var voices = new List<Voice>();
            var length = 0;
            foreach (var staff in element.Elements(Mei + "staff"))
            {
                var staffNumber = (int?)staff.Attribute("n") ?? 1;
                var accidentals = new Dictionary<(Step, int), int>();
                foreach (var layer in staff.Elements(Mei + "layer"))
                {
                    var reader = new LayerReader(ownKeys.TryGetValue(staffNumber, out var own) ? own : everyStaff ?? new Key(0), ppq, accidentals, tied, fingers);
                    reader.ReadChildren(layer, 1, 1);
                    voices.Add(new Voice(staffNumber, reader.Events, (int?)layer.Attribute("n") ?? 1));
                    length = Math.Max(length, reader.Tick);
                    if (reader.Unpitched) unpitched.Add(staffNumber);
                }
            }

            // A bar rest (mRest, mSpace) lasts the bar: the metre's, or in a short bar the other layers' length.
            if (length == 0) length = meter.BarTicks;
            voices = [.. voices.Select(v => v with { Events = [.. v.Events.Select(e => e is Rest { Length: 0 } bar ? bar with { Length = length } : e)] })];
            var pickup = (string?)element.Attribute("metcon") == "false" || (bars.Count == 0 && length < meter.BarTicks);
            // Bars are numbered in order, a pickup 0, whatever the file says: files repeat numbers (two endings both 17) or skip
            // them. Renumber puts the same numbers in the MEI, so the printed ones agree.
            number = bars.Count == 0 ? (pickup ? 0 : 1) : number + 1;
            // Repeat signs: a start before the bar (or a both after the one before), an end after it (or before the next); an
            // ending's number says which time through plays it ("1", "2", "1, 2").
            var (left, right) = ((string?)element.Attribute("left"), (string?)element.Attribute("right"));
            if (left is "rptend" or "rptboth" && bars.Count > 0) bars[^1] = bars[^1] with { RepeatEnd = true };
            var ending = element.Ancestors(Mei + "ending").FirstOrDefault();
            var endingName = (string?)ending?.Attribute("n") ?? (string?)ending?.Attribute("label") ?? "";
            var endings = Regex.Matches(endingName, @"\d+").Select(m => int.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
            var repeatStart = left is "rptstart" or "rptboth" || startsNext;
            var repeatEnd = right is "rptend" or "rptboth";
            // Its tempo marks: where (tstamp, the metre's beats from 1), and the tempo in quarter notes a minute: the metronome mark
            // printed (♩. = 60 is 90), or else what the file plays it at (a word's, like "a tempo"), if a piece could go at that.
            var tempos = new List<(int Start, double PerMinute)>();
            foreach (var mark in element.Elements(Mei + "tempo"))
            {
                var beats = ((double?)mark.Attribute("tstamp") ?? 1) - 1;
                var start = Math.Clamp((int)Math.Round(beats * Ticks.Whole / meter.Unit), 0, Math.Max(0, length - 1));
                var dotted = 2 - Math.Pow(0.5, (int?)mark.Attribute("mm.dots") ?? 0);
                var printed = (double?)mark.Attribute("mm") * 4 / (double?)mark.Attribute("mm.unit") * dotted;
                if ((printed ?? (double?)mark.Attribute("midi.bpm")) is { } perMinute and >= 20 and <= 300) tempos.Add((start, perMinute));
            }
            var tempoMarks = tempos.OrderBy(t => t.Start).ToList();
            // Fine, in words or as the file's own mark: where a D.C. or D.S. ends the music.
            var fine = element.Elements(Mei + "dir").Any(d => Regex.IsMatch(d.Value.Trim(), @"^fine\b", RegexOptions.IgnoreCase)) || element.Descendants(Mei + "repeatMark").Any(r => (string?)r.Attribute("func") == "fine");
            var bar = new Bar(number, voices) { Length = pickup ? length : null, NewKey = newKey, NewMeter = newMeter, Tempos = tempoMarks, Fine = fine };
            controls.AddRange(element.Elements().Where(e => e.Name.LocalName is "slur" or "dynam" or "hairpin" or "pedal" or "trill" or "mordent" or "turn" or "arpeg" or "fermata").Select(e => (bars.Count, e)));
            meters.Add(meter);
            if (newKey is not null && newStated && !stated.Contains(bars.Count)) stated.Add(bars.Count);
            bars.Add(bar with { RepeatStart = repeatStart, RepeatEnd = repeatEnd, Endings = endings });
            startsNext = right == "rptboth";
            (newKey, newMeter, newStated) = (null, null, false);
        }

        // The marks: on a note (startid), or by the beat (tstamp, the metre's beats from 1), tied to the note at or before it on its
        // staff with the ticks between; an end the same way (endid, or tstamp2: "2m+3" is two bars on, beat 3).
        var fileMarks = new List<Mark>();
        // A drum part: a staff whose notes have no pitch, with no key to play anywhere on it.
        unpitched.ExceptWith(bars.SelectMany(b => b.Voices).Where(v => v.Events.OfType<Notes>().Any()).Select(v => v.Staff));
        foreach (var (index, control) in controls)
        {
            // A roll's sign names what it's on: a chord or a note each, in one staff or both.
            if (control.Name.LocalName == "arpeg")
            {
                var rolled = (string?)control.Attribute("plist") ?? (string?)control.Attribute("startid") ?? "";
                fileMarks.AddRange(rolled.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(on => new Mark(MarkKind.Roll, Id(on))));
                continue;
            }

            var staves = ((string?)control.Attribute("staff") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(n => int.Parse(n, CultureInfo.InvariantCulture)).ToList();
            // A drum part's own mark (its loud and soft) is left to it: on the piano's notes it would be judged as the pianist's.
            if (staves.Count > 0 && staves.All(unpitched.Contains)) continue;
            if (Place(index, (string?)control.Attribute("startid"), (string?)control.Attribute("tstamp")) is not { } start) continue;

            var ahead = Regex.Match((string?)control.Attribute("tstamp2") ?? "", @"^(\d+)m\+([\d.]+)$");
            var end = control.Attribute("endid") is { } endId ? (Id((string)endId), 0L)
                : ahead.Success ? Place(index + int.Parse(ahead.Groups[1].Value, CultureInfo.InvariantCulture), null, ahead.Groups[2].Value) : null;
            var text = Regex.Replace(control.Value, @"\s+", " ").Trim();
            var dynamic = Regex.Match(text, "^(ppp|pp|mp|mf|p|fff|ff|fp|fz|f|sfz|sf|rfz|rf)(?![a-z])");
            MarkKind? kind = control.Name.LocalName switch
            {
                "slur" when end is not null => MarkKind.Slur,
                "hairpin" when end is not null => (string?)control.Attribute("form") == "dim" ? MarkKind.Diminuendo : MarkKind.Crescendo,
                "dynam" when text.StartsWith("cresc", StringComparison.OrdinalIgnoreCase) => MarkKind.Crescendo,
                "dynam" when text.StartsWith("dim", StringComparison.OrdinalIgnoreCase) || text.StartsWith("decresc", StringComparison.OrdinalIgnoreCase) => MarkKind.Diminuendo,
                "dynam" when dynamic.Success => MarkKind.Dynamic,
                "pedal" => (string?)control.Attribute("dir") == "up" ? MarkKind.PedalUp : MarkKind.PedalDown,
                "trill" => MarkKind.Trill,
                "mordent" => MarkKind.Mordent,
                "turn" => MarkKind.Turn,
                "fermata" => MarkKind.Fermata,
                _ => null,
            };
            if (kind is null) continue;

            // A bounce is the pedal lifted and pressed again at once: a change.
            if ((string?)control.Attribute("dir") == "bounce") fileMarks.Add(new Mark(MarkKind.PedalUp, start.Id) { StartOffset = start.Offset });
            var hasEnd = kind is MarkKind.Slur or MarkKind.Crescendo or MarkKind.Diminuendo && end is not null;
            fileMarks.Add(new Mark(kind.Value, start.Id, hasEnd ? end!.Value.Id : null, kind == MarkKind.Dynamic ? dynamic.Value : null) { StartOffset = start.Offset, EndOffset = hasEnd ? end!.Value.Offset : 0 });

            // The note at or before a beat of a bar (on the mark's staff when it has notes there), and the ticks from it to the beat.
            (string Id, long Offset)? Place(int at, string? noteId, string? beat)
            {
                if (noteId is not null) return (Id(noteId), 0);
                if (at >= bars.Count || !double.TryParse(beat, NumberStyles.Float, CultureInfo.InvariantCulture, out var beats)) return null;

                var tick = (long)Math.Round((beats - 1) * Ticks.Whole / meters[at].Unit);
                var all = bars[at].Voices.SelectMany(v => v.Events.OfType<Notes>().Where(n => !n.Grace).Select(n => (v.Staff, Notes: n))).ToList();
                var pool = all.Any(p => staves.Contains(p.Staff)) ? all.Where(p => staves.Contains(p.Staff)).Select(p => p.Notes).ToList() : all.Select(p => p.Notes).ToList();
                var anchor = pool.Where(n => n.Start <= tick).MaxBy(n => n.Start) ?? pool.MinBy(n => n.Start);
                return anchor is null ? null : (anchor.Tones.Count == 1 ? anchor.Tones[0].Id : anchor.Id, tick - anchor.Start);
            }
        }

        return new Score(startKey, startMeter, bars) { SharedRepeatStart = (string?)score.Attribute("type") == "shared-repeat-start", Title = string.IsNullOrEmpty(title) ? null : title, RhythmOnly = staffCount == 1, FileMarks = fileMarks, StatedModes = stated, StaffClefs = staffClefs, StaffKeys = staffKeys };
    }

    /// <summary>The MEI with its bars numbered as <see cref="Read"/> numbers them, so the bar numbers printed are the ones Prima says.</summary>
    public static string Renumber(string mei, Score score)
    {
        var document = XDocument.Parse(mei);
        var measures = document.Descendants(Mei + "measure").ToList();
        for (var i = 0; i < measures.Count && i < score.Bars.Count; i++) measures[i].SetAttributeValue("n", score.Bars[i].Number.ToString(CultureInfo.InvariantCulture));
        return document.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// The MEI with repeat signs round all of it, before its first bar and after its last: how music kept as MEI (a routine's
    /// exercise) is printed when it's played round and round. Everything else in it is left as it is.
    /// </summary>
    public static string WithRepeat(string mei)
    {
        var document = XDocument.Parse(mei);
        var measures = document.Descendants(Mei + "measure").ToList();
        if (measures.Count == 0) return mei;

        measures[0].SetAttributeValue("left", "rptstart");
        measures[^1].SetAttributeValue("right", "rptend");
        return document.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// The MEI without its bare tempo numbers: tempo changes a score keeps for playback (MuseScore's hidden ones, for its
    /// ritardandos), which Verovio would print on the music as numbers. A tempo with words or a note in it is printed, and stays.
    /// </summary>
    public static string WithoutBareTempos(string mei)
    {
        if (!mei.Contains("<tempo", StringComparison.Ordinal)) return mei;

        var document = XDocument.Parse(mei);
        var bare = document.Descendants(Mei + "tempo").Where(t => t.Value.Trim() is { Length: > 0 } text && text.All(c => char.IsAsciiDigit(c) || c is '.' or ',')).ToList();
        if (bare.Count == 0) return mei;

        bare.Remove();
        return document.ToString(SaveOptions.DisableFormatting);
    }

    private static string Id(string? reference) => reference?.TrimStart('#') ?? "";

    private static int? Ppq(XElement? def) => (int?)def?.Attribute("ppq") ?? (int?)def?.Descendants(Mei + "staffDef").FirstOrDefault()?.Attribute("ppq");

    // A scoreDef's key for the score: its own, which every staff prints, or else its top staff's (a lower staff's own is that
    // staff's alone, StaffKeys); at the opening, failing those, the first staff's that has one.
    private static (Key Key, bool Stated)? ReadKey(XElement? def, int topStaff, bool opening = false)
    {
        var staves = def?.Descendants(Mei + "staffDef").ToList() ?? [];
        return KeyIn(def) ?? KeyIn(staves.FirstOrDefault(s => (int?)s.Attribute("n") == topStaff))
            ?? (opening ? staves.Select(KeyIn).FirstOrDefault(k => k is not null) : null);
    }

    // The key signatures a scoreDef's staff definitions give their own staves, by staff.
    private static IEnumerable<(int Staff, Key Key)> StaffKeys(XElement? def)
    {
        foreach (var staff in def?.Descendants(Mei + "staffDef") ?? [])
        {
            if ((int?)staff.Attribute("n") is { } n && KeyIn(staff) is { } own) yield return (n, own.Key);
        }
    }

    // The key signature an element gives (a scoreDef every staff, a staffDef its own staff): MEI 4's key.sig, MEI 5's keysig (as
    // the Open Hymnal's hymns have it), or a keySig in it, with its mode where the file says it (key.mode, or the keySig's own
    // mode, as Verovio writes MusicXML's <mode>): minor, or major otherwise. A "mixed" signature, of single accidentals, isn't read.
    private static (Key Key, bool Stated)? KeyIn(XElement? element)
    {
        var keySig = element?.Element(Mei + "keySig");
        var sig = (string?)element?.Attribute("key.sig") ?? (string?)element?.Attribute("keysig") ?? (string?)keySig?.Attribute("sig");
        if (sig is null) return null;

        var mode = (string?)element!.Attribute("key.mode") ?? (string?)keySig?.Attribute("mode");
        var minor = mode == "minor";
        if (sig is "0" or "") return (new Key(0, minor), mode is "major" or "minor");
        return sig.Length > 1 && sig[^1] is 's' or 'f' && int.TryParse(sig[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count <= 7
            ? (new Key(sig[^1] == 'f' ? -count : count, minor), mode is "major" or "minor")
            : null;
    }

    // The clefs a scoreDef's staff definitions set, by staff: clef.shape, or a clef element in the staffDef. F is the bass clef;
    // any other is read as the treble (a C clef is rare in piano music).
    private static IEnumerable<(int Staff, Clef Clef)> StaffClefs(XElement? def)
    {
        foreach (var staff in def?.Descendants(Mei + "staffDef") ?? [])
        {
            var shape = (string?)staff.Attribute("clef.shape") ?? (string?)staff.Element(Mei + "clef")?.Attribute("shape");
            if (shape is not null && (int?)staff.Attribute("n") is { } n && shape != "perc") yield return (n, shape == "F" ? Clef.Bass : Clef.Treble);
        }
    }

    private static Meter? ReadMeter(XElement? def)
    {
        var holder = def?.Attribute("meter.count") is not null ? def : def?.Descendants(Mei + "staffDef").FirstOrDefault(s => s.Attribute("meter.count") is not null);
        if (holder is not null) return new Meter((int)holder.Attribute("meter.count")!, (int)holder.Attribute("meter.unit")!);

        var sig = def?.Descendants(Mei + "meterSig").FirstOrDefault();
        return sig?.Attribute("count") is null ? null : new Meter((int)sig.Attribute("count")!, (int)sig.Attribute("unit")!);
    }

    // Walks a layer's children in order, keeping the tick, through beams, tuplets, grace groups and tremolos.
    private sealed class LayerReader(Key key, int ppq, Dictionary<(Step, int), int> accidentals, List<(string Start, string End)> tied, Dictionary<string, int> fingers)
    {
        public List<Event> Events { get; } = [];

        public int Tick { get; private set; }

        /// <summary>Whether a note without a pitch (a drum's) was read.</summary>
        public bool Unpitched { get; private set; }

        public void ReadChildren(XElement parent, int actual, int normal, Tuplet? tuplet = null, bool grace = false)
        {
            foreach (var child in parent.Elements())
            {
                switch (child.Name.LocalName)
                {
                    case "beam" or "beamSpan" or "graceGrp":
                        ReadChildren(child, actual, normal, tuplet, grace || child.Name.LocalName == "graceGrp");
                        break;
                    // A tremolo: a note or chord struck again and again (bTrem), or two struck in turn (fTrem), each of which is
                    // written for the whole of the time they share, so without ticks of its own it's read at half its value.
                    case "bTrem" or "fTrem":
                    {
                        var before = Events.Count;
                        var inTurn = child.Name.LocalName == "fTrem";
                        ReadChildren(child, inTurn ? actual * 2 : actual, normal, tuplet, grace);
                        var struck = Enumerable.Range(before, Events.Count - before).Where(i => Events[i] is Notes).ToList();
                        var strokes = Strokes(child);
                        for (var k = 0; k < struck.Count; k++)
                        {
                            var kind = !inTurn || struck.Count != 2 ? TremoloKind.Repeated : k == 0 ? TremoloKind.First : TremoloKind.Second;
                            Events[struck[k]] = (Notes)Events[struck[k]] with { Tremolo = new Tremolo(kind, strokes) };
                        }
                        break;
                    }
                    case "tuplet":
                        var (num, numbase) = ((int?)child.Attribute("num") ?? 3, (int?)child.Attribute("numbase") ?? 2);
                        ReadChildren(child, actual * num, normal * numbase, new Tuplet(num, numbase), grace);
                        break;
                    case "note" or "chord":
                        ReadNotes(child, actual, normal, tuplet, grace);
                        break;
                    case "rest" or "space":
                        var restLength = Length(child, actual, normal);
                        Events.Add(new Rest(IdOf(child), Tick, restLength) { Tuplet = tuplet, Hidden = child.Name.LocalName == "space" });
                        Tick += restLength;
                        break;
                    case "mRest" or "mSpace":
                        // Its length is the bar's, set once every layer is read.
                        Events.Add(new Rest(IdOf(child), Tick, 0) { Hidden = child.Name.LocalName == "mSpace" });
                        break;
                    case "clef":
                        Events.Add(new ClefChange(Tick, (string?)child.Attribute("shape") == "F" ? Clef.Bass : Clef.Treble));
                        break;
                }
            }
        }

        private void ReadNotes(XElement element, int actual, int normal, Tuplet? tuplet, bool grace)
        {
            var isGrace = grace || element.Attribute("grace") is not null;
            var length = isGrace ? 0 : Length(element, actual, normal);
            List<XElement> notes = element.Name.LocalName == "chord" ? [.. element.Elements(Mei + "note")] : [element];
            var tones = notes.Select(note => ReadTone(note, element)).OfType<Tone>().ToList();
            // With no pitch to play, a drum's note or chord takes its time unseen, as a space does.
            if (tones.Count == 0)
            {
                if (length > 0) Events.Add(new Rest(IdOf(element), Tick, length) { Tuplet = tuplet, Hidden = true });
                Tick += length;
                Unpitched = true;
                return;
            }

            // Its articulations, on it or its notes, as attributes or elements, each a list ("stacc acc"): a staccatissimo, spiccato or
            // portato is played short as a staccato is.
            var artics = element.DescendantsAndSelf().Where(e => e.Name.LocalName is "note" or "chord" or "artic").Select(e => (string?)e.Attribute("artic")).OfType<string>()
                .SelectMany(a => a.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToHashSet();
            Events.Add(new Notes(IdOf(element), Tick, length, tones)
            {
                Tuplet = tuplet,
                Grace = isGrace,
                Articulation = artics.Overlaps(["stacc", "stacciss", "spicc", "ten-stacc"]) ? Articulation.Staccato : artics.Contains("acc") ? Articulation.Accent : artics.Contains("ten") ? Articulation.Tenuto : Articulation.None,
            });
            Tick += length;
        }

        // A note's key, or none for a note without a pitch: a drum's, which is placed on its staff (loc) but has no key to play.
        private Tone? ReadTone(XElement note, XElement holder)
        {
            if ((string?)note.Attribute("pname") is not { } pname || (int?)note.Attribute("oct") is not { } octave) return null;

            var step = Enum.Parse<Step>(pname.ToUpperInvariant());
            // The octave it's printed in (oct), and the one it sounds in, which is the key to play: under an 8va, 15ma or 8vb line
            // the file gives that as well.
            var sounds = (int?)note.Attribute("oct.ges") ?? octave;
            var accid = note.Element(Mei + "accid");
            var written = (string?)note.Attribute("accid") ?? (string?)accid?.Attribute("accid");
            var gestural = (string?)note.Attribute("accid.ges") ?? (string?)accid?.Attribute("accid.ges");
            // An accidental lasts the bar on its line or space, so the bar's earlier ones are found by the printed octave.
            int alter;
            var carried = accidentals.TryGetValue((step, octave), out var earlier);
            if (written is not null) alter = Alter(written);
            else if (gestural is not null) alter = Alter(gestural);
            else alter = carried ? earlier : key.AlterOf(step);
            // Where it comes from, for a reader: printed here, earlier in the bar, the signature's, or none printed in this bar.
            var spelling = written is not null ? Spelling.Written
                : carried && earlier == alter ? Spelling.Carried
                : alter == key.AlterOf(step) ? alter == 0 ? Spelling.Plain : Spelling.Signature
                : Spelling.Tied;
            if (written is not null) accidentals[(step, octave)] = alter;

            var id = IdOf(note);
            var tie = (string?)note.Attribute("tie") ?? (string?)holder.Attribute("tie");
            return new Tone(id, new Spelled(step, alter, sounds))
            {
                Ottava = sounds - octave,
                Spelling = spelling,
                Hidden = (string?)note.Attribute("visible") == "false" || holder != note && (string?)holder.Attribute("visible") == "false",
                Finger = fingers.TryGetValue(id, out var finger) ? finger : null,
                TieToNext = tie is "i" or "m" || tied.Any(t => t.Start == id),
                TiedFromPrevious = tie is "t" or "m" || tied.Any(t => t.End == id),
            };
        }

        private int Length(XElement element, int actual, int normal)
        {
            if (ppq > 0 && element.Attribute("dur.ppq") is { } ticks) return (int)ticks * Ticks.Quarter / ppq;

            var dur = (string?)element.Attribute("dur") ?? (string?)element.Elements(Mei + "note").FirstOrDefault()?.Attribute("dur") ?? "4";
            var baseTicks = dur switch { "long" => 4 * Ticks.Whole, "breve" => 2 * Ticks.Whole, _ => Ticks.Whole / int.Parse(dur, CultureInfo.InvariantCulture) };
            var dots = (int?)element.Attribute("dots") ?? 0;
            return baseTicks * ((1 << (dots + 1)) - 1) / (1 << dots) * normal / actual;
        }

        private static string IdOf(XElement element) => (string?)element.Attribute(Xml + "id") ?? "";

        // A tremolo's strokes: the floating beams between an fTrem's two, the slashes through a bTrem's stem ("2slash"), or its
        // unit (16: two strokes, sixteenths); three where it says none.
        private static int Strokes(XElement tremolo)
        {
            if (((int?)tremolo.Attribute("beams.float") ?? (int?)tremolo.Attribute("beams")) is { } beams and > 0) return beams;
            if ((int?)tremolo.Attribute("unitdur") is { } unit and >= 8) return (int)Math.Round(Math.Log2(unit)) - 2;
            var slashes = tremolo.DescendantsAndSelf().Select(e => (string?)e.Attribute("stem.mod")).FirstOrDefault(m => m is not null);
            return slashes is { Length: > 1 } && char.IsDigit(slashes[0]) ? slashes[0] - '0' : 3;
        }

        private static int Alter(string accid) => accid switch { "s" => 1, "f" => -1, "x" or "ss" => 2, "ff" => -2, _ => 0 };
    }
}
