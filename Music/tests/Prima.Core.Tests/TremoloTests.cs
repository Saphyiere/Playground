using Prima.Core.Music;
using Prima.Core.Scoring;

namespace Prima.Core.Tests;

/// <summary>
/// Tremolos: a note or chord struck again and again (bTrem), or two struck in turn (fTrem), each of the two written for the whole
/// of their time. Read as written, their notes named and played; a tremolo's first strike is on its beat, and its keys struck
/// again until it ends are part of it, neither slips nor extra, live, after a run, and in Wait for me; written back as read.
/// </summary>
public class TremoloTests
{
    private const long Ms = 1_000_000;
    private const double BeatNs = 500 * Ms; // 120 beats a minute
    private static long At(double beats) => (long)(beats * BeatNs);

    private static string Mei(string staffDef, string bar) => $"""
        <mei xmlns="http://www.music-encoding.org/ns/mei"><music><body><mdiv><score><scoreDef key.sig="1s" meter.count="4" meter.unit="4"><staffGrp>
        <staffDef n="1" lines="5" clef.shape="G" clef.line="2"{staffDef}/><staffDef n="2" lines="5" clef.shape="F" clef.line="4"{staffDef}/></staffGrp></scoreDef>
        <section><measure n="1"><staff n="1"><layer n="1">{bar}</layer></staff><staff n="2"><layer n="1"><note xml:id="g" pname="g" oct="2" dur="1"/></layer></staff></measure>
        </section></score></mdiv></body></music></mei>
        """;

    // In G major: an F♮ and A chord and a D struck in turn for a half note, an F after them (natural, by the sign in the
    // tremolo), and a C struck again and again for a quarter.
    private const string Bar = """
        <fTrem beams="2" beams.float="2"><chord xml:id="ch" dur="2"><note xml:id="f" pname="f" oct="4" accid="n"/><note xml:id="a" pname="a" oct="4"/></chord><note xml:id="d" pname="d" oct="5" dur="2"/></fTrem>
        <note xml:id="after" pname="f" oct="4" dur="4"/>
        <bTrem><note xml:id="c" pname="c" oct="5" dur="4" stem.mod="2slash"/></bTrem>
        """;

    private static IReadOnlyList<Notes> TopNotes(Score score) => [.. score.Bars[0].Voices.Single(v => v.Staff == 1).Events.OfType<Notes>()];

    [Fact]
    public void ATremolosNotesAreReadAsWritten()
    {
        var score = MeiReader.Read(Mei("", Bar));

        // The two in turn share the half note, a quarter each; the sign in it carries to the F after it.
        Assert.Equal([("ch", 0, 480), ("d", 480, 480), ("after", 960, 480), ("c", 1440, 480)], TopNotes(score).Select(n => (n.Id, n.Start, n.Length)));
        Assert.Equal([new Tremolo(TremoloKind.First, 2), new Tremolo(TremoloKind.Second, 2), null, new Tremolo(TremoloKind.Repeated, 2)], TopNotes(score).Select(n => n.Tremolo));
        Assert.Equal((new Spelled(Step.F, 0, 4), Spelling.Carried), (TopNotes(score)[2].Tones[0].Pitch, TopNotes(score)[2].Tones[0].Spelling));

        // Played: the first of the two for the whole half note, its keys and the second's struck again; the C struck again.
        var expected = score.Expected().Where(n => n.Staff == 1).ToList();
        Assert.Equal([("f", 0L, 960), ("a", 0L, 960), ("after", 960L, 480), ("c", 1440L, 480)], expected.Select(n => (n.Id, n.Tick, n.Length)));
        Assert.Equal([65, 69, 74], expected[0].TremoloKeys);
        Assert.Equal([72], expected[3].TremoloKeys);
        Assert.Empty(expected[2].TremoloKeys);

        // Every note is named, the second of the two too.
        Assert.Contains("d", NoteNames.Of(score).Select(n => n.Id));
    }

    [Fact]
    public void TicksAFileGivesAreTheTimeItself()
    {
        // As Verovio writes MusicXML's: each of the two already given half the half note's ticks.
        var score = MeiReader.Read(Mei(" ppq=\"480\"", """
            <fTrem beams="2" beams.float="2"><note xml:id="b" pname="b" oct="4" dur="2" dur.ppq="480"/><note xml:id="d" pname="d" oct="5" dur="2" dur.ppq="480"/></fTrem>
            <bTrem><note xml:id="c" pname="c" oct="5" dur="2" dur.ppq="960" stem.mod="1slash"/></bTrem>
            """));

        Assert.Equal([("b", 0, 480), ("d", 480, 480), ("c", 960, 960)], TopNotes(score).Select(n => (n.Id, n.Start, n.Length)));
        Assert.Equal(1, TopNotes(score)[2].Tremolo?.Strokes);
    }

    [Fact]
    public void ATremoloIsWrittenBackAsItWasRead()
    {
        var score = MeiReader.Read(Mei("", Bar));
        var mei = MeiWriter.Write(score);

        Assert.Contains("""<fTrem beams="2" beams.float="2">""", mei);
        Assert.Contains("stem.mod=\"2slash\"", mei);
        var again = MeiReader.Read(mei);
        Assert.Equal(TopNotes(score).Select(n => (n.Start, n.Length, n.Tremolo)), TopNotes(again).Select(n => (n.Start, n.Length, n.Tremolo)));
        Assert.Equal(score.Expected().Select(n => (n.Midi, n.Tick, n.Length, string.Join(" ", n.TremoloKeys))), again.Expected().Select(n => (n.Midi, n.Tick, n.Length, string.Join(" ", n.TremoloKeys))));
    }

    // C and E struck in turn for a half note, sixteenths, then a D.
    private static readonly List<ExpectedNote> InTurn = [new("t", 72, 1, 1, 0, 960, null) { TremoloKeys = [72, 76] }, new("u", 74, 1, 1, 960, 480, null)];

    private static IEnumerable<(int Midi, double Beat)> Alternating() => Enumerable.Range(0, 8).Select(i => (i % 2 == 0 ? 72 : 76, i * 0.25)).Append((74, 2.0));

    [Fact]
    public void ATremolosStrikesAreNeitherSlipsNorExtra()
    {
        var played = Alternating().Select(p => new PlayedNote(p.Midi, At(p.Beat), At(p.Beat + 0.2), 70)).ToList();
        var result = PassageScorer.Score(InTurn, At, 480, BeatNs, 4 * BeatNs, played, 0, new HashSet<string> { "t" });

        Assert.Equal((2, 0, 0, 0), (result.Right, result.Wrong, result.Missed, result.Extra));
        Assert.True(result.Clean);
    }

    [Fact]
    public void LiveATremolosStrikesAfterItsFirstMakeNoMark()
    {
        var judge = new LiveJudge(InTurn, At, 480, BeatNs, 0, new HashSet<string> { "t" });

        var marks = Alternating().Select(p => judge.Play(p.Midi, At(p.Beat))).ToList();

        Assert.Equal(LiveKind.Right, marks[0]!.Kind);
        Assert.All(marks.Skip(1).Take(7), Assert.Null);
        Assert.Equal(LiveKind.Right, marks[^1]!.Kind);
        Assert.Empty(judge.Due(At(4)));
    }

    [Fact]
    public void WaitForMeLetsATremoloBePlayedThrough()
    {
        var judge = new WaitJudge(InTurn, new HashSet<string> { "t" });

        foreach (var (midi, beat) in Alternating()) judge.Play(midi, At(beat));

        Assert.Equal(0, judge.Result().WrongKeys);
        Assert.True(judge.Done);
    }
}
