using Prima.Core.Music;
using Prima.Core.Scoring;

namespace Prima.Core.Tests;

/// <summary>
/// What's printed is what's played: a note the file hides (its playback alone) isn't played, named or written out visible; and a
/// key two voices or both hands share at one moment is struck once, so one key answers every copy, after a run, as it's played
/// and in Wait for me, and its name is printed once on its staff.
/// </summary>
public class HiddenAndSharedNotesTests
{
    private const long Ms = 1_000_000;
    private const double BeatNs = 500 * Ms; // 120 beats a minute
    private static long At(double beats) => (long)(beats * BeatNs);

    // One bar of 4/4. The right hand's two voices share B4 on beat 1, and its lower voice's G4 on beat 3 is the left hand's too.
    // A hidden F5 (the file's playback note) and a hidden chord in the left hand aren't printed.
    private const string Mei = """
        <mei xmlns="http://www.music-encoding.org/ns/mei"><music><body><mdiv><score><scoreDef key.sig="0" meter.count="4" meter.unit="4"><staffGrp>
        <staffDef n="1" lines="5" clef.shape="G" clef.line="2"/><staffDef n="2" lines="5" clef.shape="F" clef.line="4"/></staffGrp></scoreDef>
        <section><measure n="1">
        <staff n="1"><layer n="1"><note xml:id="b1" pname="b" oct="4" dur="4"/><note xml:id="d5" pname="d" oct="5" dur="4"/><note xml:id="e5" pname="e" oct="5" dur="2"/></layer>
        <layer n="2"><note xml:id="b2" pname="b" oct="4" dur="2"/><note xml:id="g4" pname="g" oct="4" dur="2"/></layer>
        <layer n="3"><note xml:id="h" pname="f" oct="5" dur="4" visible="false"/><space dur="2" dots="1"/></layer></staff>
        <staff n="2"><layer n="1"><note xml:id="c3" pname="c" oct="3" dur="2"/><note xml:id="g4l" pname="g" oct="4" dur="2"/></layer>
        <layer n="2"><chord xml:id="hc" dur="1" visible="false"><note xml:id="hc1" pname="e" oct="3"/><note xml:id="hc2" pname="g" oct="3"/></chord></layer></staff>
        </measure></section></score></mdiv></body></music></mei>
        """;

    private static readonly Score Read = MeiReader.Read(Mei);

    [Fact]
    public void AHiddenNoteIsntPlayedNamedOrWrittenOutVisible()
    {
        var tones = Read.Bars[0].Voices.SelectMany(v => v.Events.OfType<Notes>()).SelectMany(n => n.Tones).ToDictionary(t => t.Id);
        Assert.Equal(["h", "hc1", "hc2"], tones.Values.Where(t => t.Hidden).Select(t => t.Id).Order());

        Assert.Equal(["b1", "b2", "c3", "d5", "e5", "g4", "g4l"], Read.Expected().Select(n => n.Id).Order());
        Assert.DoesNotContain(NoteNames.Of(Read), n => n.Id is "h" or "hc1" or "hc2");

        // Written back, as a routine's passage of a piece is, they stay hidden.
        var again = MeiReader.Read(MeiWriter.Write(Read));
        Assert.Equal(["h", "hc1", "hc2"], again.Bars[0].Voices.SelectMany(v => v.Events.OfType<Notes>()).SelectMany(n => n.Tones).Where(t => t.Hidden).Select(t => t.Id).Order());
        Assert.Equal(Read.Expected().Select(n => (n.Id, n.Tick, n.Midi)), again.Expected().Select(n => (n.Id, n.Tick, n.Midi)));
    }

    [Fact]
    public void AKeyTwoVoicesShareIsNamedOnceOnItsStaff()
    {
        var named = NoteNames.Of(Read).ToDictionary(n => n.Id);

        // The second voice's B4 is printed with the first's; the left hand's G4 is printed on its own staff, and named there.
        Assert.Equal((false, true), (named["b1"].Doubled, named["b2"].Doubled));
        Assert.Equal((false, false), (named["g4"].Doubled, named["g4l"].Doubled));
    }

    // Every printed key struck once at its moment: B4 and C3 together, D5, then E5 and the shared G4 together.
    private static List<PlayedNote> AsPrinted(int firstKey = 71) =>
    [
        new(firstKey, At(0), At(1), 70), new(48, At(0), At(2), 70), new(74, At(1), At(2), 70), new(76, At(2), At(4), 70), new(67, At(2), At(4), 70),
    ];

    [Fact]
    public void OneKeyAnswersEveryCopyOfASharedKeyAfterARun()
    {
        var result = PassageScorer.Score(Read.Expected(), At, 480, BeatNs, 4 * BeatNs, AsPrinted(), 0);

        Assert.Equal((7, 0, 0, 0), (result.Right, result.Wrong, result.Missed, result.Extra));
        Assert.True(result.Clean);
    }

    [Fact]
    public void ASlipOnASharedKeyIsASlipOnEachCopy()
    {
        // A4, then B4 at once: the shared B4 is wrong in both voices, and neither key is extra.
        List<PlayedNote> played = [new(69, At(0) - 30 * Ms, At(0.5), 70), .. AsPrinted()];
        var result = PassageScorer.Score(Read.Expected(), At, 480, BeatNs, 4 * BeatNs, played, 0);
        var expected = Read.Expected();

        Assert.Equal([Outcome.Wrong, Outcome.Wrong], expected.Select((n, i) => (n, i)).Where(x => x.n.Id is "b1" or "b2").Select(x => result.Notes[x.i].Outcome));
        Assert.Equal((5, 2, 0, 0), (result.Right, result.Wrong, result.Missed, result.Extra));
    }

    [Fact]
    public void AsItsPlayedOneKeyAnswersEveryCopyAndNoneIsMissed()
    {
        var judge = new LiveJudge(Read.Expected(), At, 480, BeatNs, 0);

        var marks = AsPrinted().OrderBy(p => p.OnNs).Select(p => judge.Play(p.Midi, p.OnNs)).ToList();

        Assert.All(marks, m => Assert.Equal(LiveKind.Right, m!.Kind));
        Assert.Empty(judge.Due(At(8)));
    }

    [Fact]
    public void WaitForMeTakesOneKeyForEveryCopy()
    {
        var judge = new WaitJudge(Read.Expected());

        foreach (var key in AsPrinted()) judge.Play(key.Midi, key.OnNs);

        Assert.True(judge.Done);
        Assert.Equal(0, judge.Result().WrongKeys);
    }
}
