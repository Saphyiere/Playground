using System.Globalization;
using System.Xml;

namespace Prima.Core.Music;

/// <summary>
/// Writes a score as MEI for Verovio to engrave: the grand staff (or one rhythm line), every note, chord, rest and bar with its id,
/// its repeat signs and endings, beams by the beat, tuplets, tremolos, ties, accidentals as a printed score shows them (the key
/// signature's and those earlier in the bar aren't repeated), notes under an octave line where they're printed with the octave
/// they sound in, and the line over them, and the printed marks. No XML declaration: Verovio reads the text as it is.
/// </summary>
public static class MeiWriter
{
    private const string Ns = "http://www.music-encoding.org/ns/mei";
    private const string XmlNs = "http://www.w3.org/XML/1998/namespace";

    public static string Write(Score score, double bpm = 80)
    {
        var text = new StringWriter(CultureInfo.InvariantCulture);
        using (var xml = XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true }))
        {
            xml.WriteStartElement("mei", Ns);
            xml.WriteAttributeString("meiversion", "5.0");
            xml.WriteStartElement("meiHead", Ns);
            xml.WriteStartElement("fileDesc", Ns);
            xml.WriteStartElement("titleStmt", Ns);
            xml.WriteElementString("title", Ns, score.Title ?? "");
            xml.WriteEndElement();
            xml.WriteElementString("pubStmt", Ns, "");
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteStartElement("music", Ns);
            xml.WriteStartElement("body", Ns);
            xml.WriteStartElement("mdiv", Ns);
            xml.WriteStartElement("score", Ns);
            if (score.SharedRepeatStart) xml.WriteAttributeString("type", "shared-repeat-start");

            xml.WriteStartElement("scoreDef", Ns);
            WriteSignature(xml, score.Key, score.ShowMeter ? score.Meter : null);
            if (!score.ShowMeter) xml.WriteAttributeString("mnum.visible", "false");
            xml.WriteAttributeString("midi.bpm", bpm.ToString("0.###", CultureInfo.InvariantCulture));
            xml.WriteStartElement("staffGrp", Ns);
            if (score.RhythmOnly) WriteStaffDef(xml, 1, null);
            else
            {
                xml.WriteAttributeString("symbol", "brace");
                xml.WriteAttributeString("bar.thru", "true");
                WriteStaffDef(xml, 1, Clef.Treble);
                WriteStaffDef(xml, 2, Clef.Bass);
            }
            xml.WriteEndElement();
            xml.WriteEndElement();

            xml.WriteStartElement("section", Ns);
            var octaves = OctaveLines(score);
            var staffOf = score.Bars.SelectMany(b => b.Voices.SelectMany(v => v.Events.SelectMany(e => Ids(e).Select(id => (id, v.Staff))))).ToDictionary(p => p.id, p => p.Staff);
            var barOf = score.Bars.SelectMany(b => b.Voices.SelectMany(v => v.Events.SelectMany(Ids)).Select(id => (id, b.Number))).ToDictionary(p => p.id, p => p.Number);
            var signatures = score.WithSignatures().ToList();
            // The ending the bars being written are under ("1", "2", "1, 2"), as MeiReader reads it back; none: "".
            var ending = "";
            for (var i = 0; i < signatures.Count; i++)
            {
                var (bar, key, meter) = signatures[i];
                var under = string.Join(", ", bar.Endings);
                if (under != ending)
                {
                    if (ending.Length > 0) xml.WriteEndElement();
                    if (under.Length > 0)
                    {
                        xml.WriteStartElement("ending", Ns);
                        xml.WriteAttributeString("n", under);
                    }
                    ending = under;
                }
                if (i > 0 && (bar.NewKey is not null || bar.NewMeter is not null))
                {
                    xml.WriteStartElement("scoreDef", Ns);
                    WriteSignature(xml, bar.NewKey, bar.NewMeter);
                    xml.WriteEndElement();
                }

                var length = bar.Length ?? meter.BarTicks;
                xml.WriteStartElement("measure", Ns);
                xml.WriteAttributeString("n", bar.Number.ToString(CultureInfo.InvariantCulture));
                xml.WriteAttributeString("id", XmlNs, bar.Id);
                if (length < meter.BarTicks) xml.WriteAttributeString("metcon", "false");
                // Its bar lines: a repeat's signs where it has them, as MeiReader reads them back; the closing line on the last bar.
                if (bar.RepeatStart && score.ShowMeter) xml.WriteAttributeString("left", "rptstart");
                if (!score.ShowMeter) xml.WriteAttributeString("right", "invis");
                else if (bar.RepeatEnd) xml.WriteAttributeString("right", "rptend");
                else if (i == signatures.Count - 1) xml.WriteAttributeString("right", "end");
                foreach (var staff in bar.Voices.Select(v => v.Staff).Distinct().Order())
                {
                    xml.WriteStartElement("staff", Ns);
                    xml.WriteAttributeString("n", staff.ToString(CultureInfo.InvariantCulture));
                    // The bar's accidentals so far on this staff, by letter and octave; they carry across layers, as printed.
                    var accidentals = new Dictionary<(Step, int), int>();
                    foreach (var voice in bar.Voices.Where(v => v.Staff == staff).OrderBy(v => v.Layer))
                    {
                        xml.WriteStartElement("layer", Ns);
                        xml.WriteAttributeString("n", voice.Layer.ToString(CultureInfo.InvariantCulture));
                        WriteEvents(xml, voice.Events, key, meter, length, accidentals, score.RhythmOnly);
                        xml.WriteEndElement();
                    }
                    xml.WriteEndElement();
                }

                // Fingers go above the treble staff and below the bass; where a staff has two lines, above for its upper line and below for its lower.
                var layered = bar.Voices.GroupBy(v => v.Staff).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
                foreach (var tone in bar.Voices.SelectMany(v => v.Events.OfType<Notes>().SelectMany(n => n.Tones.Select(t => (Tone: t, v.Staff, v.Layer)))).Where(p => p.Tone.Finger is not null))
                {
                    xml.WriteStartElement("fing", Ns);
                    xml.WriteAttributeString("startid", "#" + tone.Tone.Id);
                    xml.WriteAttributeString("staff", tone.Staff.ToString(CultureInfo.InvariantCulture));
                    xml.WriteAttributeString("place", (layered.Contains(tone.Staff) ? tone.Layer == 1 : tone.Staff == 1) ? "above" : "below");
                    xml.WriteString(tone.Tone.Finger!.Value.ToString(CultureInfo.InvariantCulture));
                    xml.WriteEndElement();
                }

                foreach (var mark in score.Marks.Where(m => barOf.GetValueOrDefault(m.StartId, -1) == bar.Number)) WriteMark(xml, mark, staffOf.GetValueOrDefault(mark.StartId, 1));
                foreach (var line in octaves.Where(l => l.Bar == bar.Number))
                {
                    xml.WriteStartElement("octave", Ns);
                    xml.WriteAttributeString("staff", line.Staff.ToString(CultureInfo.InvariantCulture));
                    xml.WriteAttributeString("dis", Math.Abs(line.Shift) == 2 ? "15" : "8");
                    xml.WriteAttributeString("dis.place", line.Shift > 0 ? "above" : "below");
                    xml.WriteAttributeString("startid", "#" + line.StartId);
                    xml.WriteAttributeString("endid", "#" + line.EndId);
                    xml.WriteEndElement();
                }
                // Its tempos (a MIDI file's own), unprinted, for what it goes at: each at its beat, as MeiReader reads them back.
                foreach (var (start, perMinute) in bar.Tempos)
                {
                    xml.WriteStartElement("tempo", Ns);
                    xml.WriteAttributeString("tstamp", (1 + start * meter.Unit / (double)Ticks.Whole).ToString("0.###", CultureInfo.InvariantCulture));
                    xml.WriteAttributeString("staff", "1");
                    xml.WriteAttributeString("midi.bpm", perMinute.ToString("0.###", CultureInfo.InvariantCulture));
                    xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            if (ending.Length > 0) xml.WriteEndElement();

            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndElement();
        }
        return text.ToString();
    }

    private sealed record OctaveLine(int Staff, int Shift, int Bar, long Start, long End, string StartId, string EndId);

    /// <summary>
    /// The octave lines over notes printed an octave or two from where they sound (<see cref="Tone.Ottava"/>), so a piece, and any
    /// stretch of it, shows them wherever its notes are: each voice's run of notes shifted alike, through its rests, from its first
    /// note to its last; runs on one staff that overlap are one line, so two voices don't print two. A run whose first note an
    /// <see cref="MarkKind.OctaveUp"/> mark starts on is the mark's to draw.
    /// </summary>
    private static List<OctaveLine> OctaveLines(Score score)
    {
        var runs = new List<OctaveLine>();
        var open = new Dictionary<(int Staff, int Layer), OctaveLine>();
        var position = 0L;
        foreach (var (bar, _, meter) in score.WithSignatures())
        {
            foreach (var voice in bar.Voices)
            {
                var lane = (voice.Staff, voice.Layer);
                foreach (var note in voice.Events.OfType<Notes>().OrderBy(n => n.Start))
                {
                    var shift = note.Tones[0].Ottava;
                    if (open.TryGetValue(lane, out var prior) && prior.Shift != shift)
                    {
                        runs.Add(prior);
                        open.Remove(lane);
                    }
                    if (shift == 0) continue;

                    var id = note.Tones.Count == 1 ? note.Tones[0].Id : note.Id;
                    var end = position + note.Start + (note.Grace ? 0 : note.Length);
                    open[lane] = open.TryGetValue(lane, out prior) ? prior with { End = end, EndId = id } : new(voice.Staff, shift, bar.Number, position + note.Start, end, id, id);
                }
            }
            position += bar.Length ?? meter.BarTicks;
        }
        runs.AddRange(open.Values);

        var marked = score.Marks.Where(m => m.Kind == MarkKind.OctaveUp).Select(m => m.StartId).ToHashSet();
        var lines = new List<OctaveLine>();
        foreach (var group in runs.Where(r => !marked.Contains(r.StartId)).GroupBy(r => (r.Staff, r.Shift)))
        {
            var joined = new List<OctaveLine>();
            foreach (var run in group.OrderBy(r => r.Start).ThenBy(r => r.End))
            {
                if (joined.Count == 0 || run.Start > joined[^1].End) joined.Add(run);
                else if (run.End >= joined[^1].End) joined[^1] = joined[^1] with { End = run.End, EndId = run.EndId };
            }
            lines.AddRange(joined);
        }
        return lines;
    }

    private static IEnumerable<string> Ids(Event e) => e switch
    {
        Notes n => n.Tones.Select(t => t.Id).Append(n.Id).Distinct(),
        Rest r => [r.Id],
        _ => [],
    };

    private static void WriteSignature(XmlWriter xml, Key? key, Meter? meter)
    {
        if (key is { } k) xml.WriteAttributeString("key.sig", k.Fifths == 0 ? "0" : $"{Math.Abs(k.Fifths)}{(k.Fifths > 0 ? "s" : "f")}");
        // A minor key says so, as MeiReader reads it back: the signature alone is its relative major's too.
        if (key is { Minor: true }) xml.WriteAttributeString("key.mode", "minor");
        if (meter is not { } m) return;

        xml.WriteAttributeString("meter.count", m.Count.ToString(CultureInfo.InvariantCulture));
        xml.WriteAttributeString("meter.unit", m.Unit.ToString(CultureInfo.InvariantCulture));
    }

    private static void WriteStaffDef(XmlWriter xml, int n, Clef? clef)
    {
        xml.WriteStartElement("staffDef", Ns);
        xml.WriteAttributeString("n", n.ToString(CultureInfo.InvariantCulture));
        xml.WriteAttributeString("lines", clef is null ? "1" : "5");
        xml.WriteAttributeString("clef.shape", clef switch { Clef.Treble => "G", Clef.Bass => "F", _ => "perc" });
        if (clef is not null) xml.WriteAttributeString("clef.line", clef == Clef.Treble ? "2" : "4");
        xml.WriteEndElement();
    }

    // Writes a layer's events, wrapping tuplets in <tuplet> and beamable runs within one beam group in <beam>.
    private static void WriteEvents(XmlWriter xml, IReadOnlyList<Event> events, Key key, Meter meter, int barLength, Dictionary<(Step, int), int> accidentals, bool onTheLine)
    {
        var i = 0;
        while (i < events.Count)
        {
            if (events[i].Tuplet is { } tuplet)
            {
                var end = i;
                while (end < events.Count && ReferenceEquals(events[end].Tuplet, tuplet)) end++;
                xml.WriteStartElement("tuplet", Ns);
                xml.WriteAttributeString("num", tuplet.Actual.ToString(CultureInfo.InvariantCulture));
                xml.WriteAttributeString("numbase", tuplet.Normal.ToString(CultureInfo.InvariantCulture));
                WriteBeamed(xml, events.Skip(i).Take(end - i).ToList(), key, meter, barLength, accidentals, wholeGroup: true, onTheLine);
                xml.WriteEndElement();
                i = end;
                continue;
            }

            var run = i;
            while (run < events.Count && events[run].Tuplet is null) run++;
            WriteBeamed(xml, events.Skip(i).Take(run - i).ToList(), key, meter, barLength, accidentals, wholeGroup: false, onTheLine);
            i = run;
        }
    }

    private static void WriteBeamed(XmlWriter xml, List<Event> events, Key key, Meter meter, int barLength, Dictionary<(Step, int), int> accidentals, bool wholeGroup, bool onTheLine)
    {
        var groups = BeamGroups(meter);
        var i = 0;
        while (i < events.Count)
        {
            var end = i;
            if (Beamable(events[i]))
            {
                var group = wholeGroup ? 0 : GroupOf(events[i].Start, groups);
                while (end < events.Count && Beamable(events[end]) && (wholeGroup || GroupOf(events[end].Start, groups) == group)) end++;
            }

            if (end - i >= 2)
            {
                xml.WriteStartElement("beam", Ns);
                for (var k = i; k < end;) k += WriteStruck(xml, events, k, key, barLength, accidentals, onTheLine);
                xml.WriteEndElement();
                i = end;
            }
            else i += WriteStruck(xml, events, i, key, barLength, accidentals, onTheLine);
        }
    }

    // Writes the event at i, in its tremolo if it's in one: a note or chord struck again and again in a <bTrem> (its strokes as
    // slashes on its stem), two struck in turn in an <fTrem>, each written for the whole of their time. How many it wrote.
    private static int WriteStruck(XmlWriter xml, List<Event> events, int i, Key key, int barLength, Dictionary<(Step, int), int> accidentals, bool onTheLine)
    {
        switch (events[i])
        {
            case Notes { Tremolo: { Kind: TremoloKind.First } tremolo } first when i + 1 < events.Count && events[i + 1] is Notes { Tremolo.Kind: TremoloKind.Second } second:
                xml.WriteStartElement("fTrem", Ns);
                var beams = Math.Max(1, tremolo.Strokes).ToString(CultureInfo.InvariantCulture);
                xml.WriteAttributeString("beams", beams);
                xml.WriteAttributeString("beams.float", beams);
                WriteEvent(xml, first with { Length = first.Length * 2 }, key, barLength, accidentals, onTheLine);
                WriteEvent(xml, second with { Length = second.Length * 2 }, key, barLength, accidentals, onTheLine);
                xml.WriteEndElement();
                return 2;
            case Notes { Tremolo: not null } repeated:
                xml.WriteStartElement("bTrem", Ns);
                WriteEvent(xml, repeated, key, barLength, accidentals, onTheLine);
                xml.WriteEndElement();
                return 1;
            default:
                WriteEvent(xml, events[i], key, barLength, accidentals, onTheLine);
                return 1;
        }
    }

    // Any note written shorter than a quarter has a flag, so it can go under a beam: a dotted eighth with its sixteenth too. Two
    // struck in turn have their tremolo's beams between them instead.
    private static bool Beamable(Event e) => e is Notes { Grace: false } n && n.Tremolo?.Kind is null or TremoloKind.Repeated && Written(n) < Ticks.Quarter;

    // Where beams break, as tick boundaries in the bar: the beat, or for 3/8 the bar, 5/8 2+3, 7/8 2+2+3, 2/2 the half.
    private static int[] BeamGroups(Meter meter) => (meter.Count, meter.Unit) switch
    {
        (5, 8) => [0, 480, 1200],
        (7, 8) => [0, 480, 960, 1680],
        (3, 8) => [0, 720],
        (2, 2) => [0, 960, 1920],
        _ => Enumerable.Range(0, meter.Beats + 1).Select(b => b * meter.BeatTicks).ToArray(),
    };

    private static int GroupOf(int start, int[] boundaries) => boundaries.Count(b => b <= start);

    private static int Written(Event e) => e.Tuplet is { } t ? e.Length * t.Actual / t.Normal : e.Length;

    private static void WriteEvent(XmlWriter xml, Event e, Key key, int barLength, Dictionary<(Step, int), int> accidentals, bool onTheLine)
    {
        switch (e)
        {
            case ClefChange clef:
                xml.WriteStartElement("clef", Ns);
                xml.WriteAttributeString("shape", clef.Clef == Clef.Treble ? "G" : "F");
                xml.WriteAttributeString("line", clef.Clef == Clef.Treble ? "2" : "4");
                xml.WriteEndElement();
                return;
            case Rest { Hidden: true } space:
                xml.WriteStartElement(space.Length == barLength && space.Start == 0 ? "mSpace" : "space", Ns);
                if (space.Length != barLength || space.Start != 0) WriteDuration(xml, Written(space));
                xml.WriteEndElement();
                return;
            case Rest rest when rest.Length == barLength && rest.Start == 0:
                xml.WriteStartElement("mRest", Ns);
                xml.WriteAttributeString("id", XmlNs, rest.Id);
                xml.WriteEndElement();
                return;
            case Rest rest:
                xml.WriteStartElement("rest", Ns);
                xml.WriteAttributeString("id", XmlNs, rest.Id);
                WriteDuration(xml, Written(rest));
                xml.WriteEndElement();
                return;
            case Notes { Tones.Count: 1 } single:
                WriteNote(xml, single.Tones[0], single, key, accidentals, inChord: false, onTheLine);
                return;
            case Notes chord:
                xml.WriteStartElement("chord", Ns);
                xml.WriteAttributeString("id", XmlNs, chord.Id);
                WriteDuration(xml, Written(chord));
                if (chord.Tones.All(t => t.Hidden)) xml.WriteAttributeString("visible", "false");
                WriteNoteFlags(xml, chord);
                foreach (var tone in chord.Tones.OrderBy(t => t.Pitch.Midi)) WriteNote(xml, tone, chord, key, accidentals, inChord: true, onTheLine);
                xml.WriteEndElement();
                return;
        }
    }

    private static void WriteNote(XmlWriter xml, Tone tone, Notes notes, Key key, Dictionary<(Step, int), int> accidentals, bool inChord, bool onTheLine)
    {
        // Printed where it's written; under an octave line, with the octave it sounds in as well.
        var printed = tone.Written;
        xml.WriteStartElement("note", Ns);
        xml.WriteAttributeString("id", XmlNs, tone.Id);
        xml.WriteAttributeString("pname", printed.Step.ToString().ToLowerInvariant());
        xml.WriteAttributeString("oct", printed.Octave.ToString(CultureInfo.InvariantCulture));
        if (tone.Ottava != 0) xml.WriteAttributeString("oct.ges", tone.Pitch.Octave.ToString(CultureInfo.InvariantCulture));
        if (tone.Hidden) xml.WriteAttributeString("visible", "false");
        if (onTheLine) xml.WriteAttributeString("loc", "0");
        if (!inChord)
        {
            WriteDuration(xml, Written(notes));
            WriteNoteFlags(xml, notes);
        }

        // An accidental lasts the bar on its line or space.
        var place = (printed.Step, printed.Octave);
        var current = accidentals.TryGetValue(place, out var alter) ? alter : key.AlterOf(tone.Pitch.Step);
        accidentals[place] = tone.Pitch.Alter;
        // One that isn't printed is said as it sounds, and there a double sharp is "ss": "x" is only its printed sign, and Verovio
        // drops an "x" here with a warning (a second F double sharp in a bar of G sharp minor).
        if (tone.Pitch.Alter != current && !tone.TiedFromPrevious) xml.WriteAttributeString("accid", Accid(tone.Pitch.Alter));
        else if (tone.Pitch.Alter != 0) xml.WriteAttributeString("accid.ges", tone.Pitch.Alter == 2 ? "ss" : Accid(tone.Pitch.Alter));

        if (tone.TieToNext || tone.TiedFromPrevious) xml.WriteAttributeString("tie", tone.TieToNext && tone.TiedFromPrevious ? "m" : tone.TieToNext ? "i" : "t");
        xml.WriteEndElement();
    }

    private static void WriteNoteFlags(XmlWriter xml, Notes notes)
    {
        if (notes.Grace) xml.WriteAttributeString("grace", "unacc");
        if (notes.Tremolo is { Kind: TremoloKind.Repeated } tremolo) xml.WriteAttributeString("stem.mod", $"{Math.Clamp(tremolo.Strokes, 1, 6)}slash");
        if (notes.Articulation != Articulation.None) xml.WriteAttributeString("artic", notes.Articulation switch { Articulation.Staccato => "stacc", Articulation.Accent => "acc", _ => "ten" });
    }

    private static string Accid(int alter) => alter switch { 2 => "x", 1 => "s", -1 => "f", -2 => "ff", _ => "n" };

    private static void WriteDuration(XmlWriter xml, int written)
    {
        for (var dots = 0; dots <= 2; dots++)
        {
            // A dotted note lasts its base plus half, plus a quarter: base × (2 - 1/2^dots).
            var baseTicks = written * (1 << dots) / ((1 << (dots + 1)) - 1);
            if (baseTicks * ((1 << (dots + 1)) - 1) != written * (1 << dots) || Ticks.Whole % baseTicks != 0) continue;

            var dur = Ticks.Whole / baseTicks;
            if (dur is not (1 or 2 or 4 or 8 or 16 or 32 or 64)) continue;

            xml.WriteAttributeString("dur", dur.ToString(CultureInfo.InvariantCulture));
            if (dots > 0) xml.WriteAttributeString("dots", dots.ToString(CultureInfo.InvariantCulture));
            return;
        }
        throw new ArgumentException($"{written} ticks isn't a note value.");
    }

    private static void WriteMark(XmlWriter xml, Mark mark, int staff)
    {
        (string Name, (string, string)[] Attributes) element = mark.Kind switch
        {
            MarkKind.Dynamic => ("dynam", [("place", "below")]),
            MarkKind.Slur => ("slur", []),
            MarkKind.Crescendo => ("hairpin", [("form", "cres"), ("place", "below")]),
            MarkKind.Diminuendo => ("hairpin", [("form", "dim"), ("place", "below")]),
            MarkKind.PedalDown => ("pedal", [("dir", "down")]),
            MarkKind.PedalUp => ("pedal", [("dir", "up")]),
            MarkKind.OctaveUp => ("octave", [("dis", "8"), ("dis.place", "above")]),
            MarkKind.Fermata => ("fermata", []),
            MarkKind.Roll => ("arpeg", []),
            MarkKind.Trill => ("trill", []),
            MarkKind.Text => ("dir", [("place", "above")]),
            _ => ("mordent", []),
        };
        xml.WriteStartElement(element.Name, Ns);
        xml.WriteAttributeString("staff", staff.ToString(CultureInfo.InvariantCulture));
        xml.WriteAttributeString("startid", "#" + mark.StartId);
        if (mark.EndId is not null) xml.WriteAttributeString("endid", "#" + mark.EndId);
        foreach (var (attribute, value) in element.Attributes) xml.WriteAttributeString(attribute, value);
        if (mark.Text is not null) xml.WriteString(mark.Text);
        xml.WriteEndElement();
    }
}
