using Microsoft.AspNetCore.Components;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.UI.Practice;

namespace Prima.UI.Pages;

/// <summary>
/// The key a host writes its music in (an exercise's screen): the keys it can be written in, the one on the stand, the one it's
/// written in first (As written), what each is called there, and what to do when one is chosen. More's Key offers these in place
/// of moving the music, so it's the same key as the host's own.
/// </summary>
public sealed record HostKeys(IReadOnlyList<Key> Offered, Key Now, Key Own, Func<Key, string> Name, Func<Key, Task> Choose);

/// <summary>
/// The piece's practice screen is practice mode for every screen that plays music from a score: a piece's own page uses all of it,
/// and a screen that hosts it (an exercise's) gives it the music to practise and its own options. Those it shows where it's told
/// and leaves to the host: what they do isn't practice mode's to know (the owner, 3 December 2026: "just showing buttons that
/// delegate options that the exercise delegates to"). So whatever practice mode has, a host's screen has too, now and later.
/// A host can give: the music (written from its own choices, given again as they change), the words over the title, its own in
/// the foot and over the music, a key of its own on the bar in full screen, More's Key, About's words, a line over the stand,
/// how its runs are kept (a routine keeps its own), and what a run is asked to be (a routine's mode, hands and tempo). Unset, the
/// piece is the Library's, as it always was.
/// </summary>
public partial class Piece
{
    /// <summary>The music to practise, from the host (an exercise's, written as its options say); null: the piece's own.</summary>
    [Parameter] public string? HostMusic { get; set; }

    /// <summary>
    /// The piece as the host has it, kept in the Library as it opens if it isn't there yet (an exercise whose file isn't stored,
    /// or not yet): so it has a place for its runs, its marks and where it was left, as every piece has.
    /// </summary>
    [Parameter] public Prima.UI.Storage.PieceRecord? HostPiece { get; set; }

    /// <summary>What the host's screen is, over the title in place of the composer and work: an exercise's section, Hanon's course.</summary>
    [Parameter] public string? HostKicker { get; set; }

    /// <summary>The host's own on the foot's left, before the bars: an exercise's card.</summary>
    [Parameter] public RenderFragment? FootWhat { get; set; }

    /// <summary>The host's own on the foot's right, before the clocks: its way on (the next exercise, a routine's keys).</summary>
    [Parameter] public RenderFragment? FootOn { get; set; }

    /// <summary>The host's own on the bar while full screen takes the foot away: an exercise's key.</summary>
    [Parameter] public RenderFragment? BarKeys { get; set; }

    /// <summary>The host's own over the music while it's open, in the music's place as About is: an exercise's Change.</summary>
    [Parameter] public RenderFragment? Over { get; set; }

    /// <summary>The host's own words in About: an exercise's how and what to notice.</summary>
    [Parameter] public RenderFragment? AboutHost { get; set; }

    /// <summary>A line over the stand, while there's one to say: what a routine's activity asks.</summary>
    [Parameter] public RenderFragment? Note { get; set; }

    /// <summary>The key, where the host writes the music in it: More's Key is then the host's.</summary>
    [Parameter] public HostKeys? HostKey { get; set; }

    /// <summary>Opens straight into Practice, as it is (not full screen), with no front: an exercise's screen.</summary>
    [Parameter] public bool OpensInPractice { get; set; }

    /// <summary>Whether Practice keeps a session, with its clocks and its look back: not where the host keeps time (a routine, a course).</summary>
    [Parameter] public bool Sessions { get; set; } = true;

    /// <summary>Each run, kept by the host instead of as the piece's: a routine's, kept as its own.</summary>
    [Parameter] public Func<PlayOutcome, Task>? KeepRun { get; set; }

    /// <summary>Told after each run is kept, whoever keeps it: a course moving on.</summary>
    [Parameter] public EventCallback<PlayOutcome> OnRun { get; set; }

    /// <summary>Told as each run starts: a routine's clock.</summary>
    [Parameter] public EventCallback OnRunStarting { get; set; }

    /// <summary>Told as a run starts and ends, so the host's options wait meanwhile.</summary>
    [Parameter] public EventCallback<bool> PlayingChanged { get; set; }

    /// <summary>The mode a run is asked to be in, by the host (a routine's recipe); null: as chosen on the bar.</summary>
    [Parameter] public PlayMode? Ask { get; set; }

    /// <summary>A run played to its end goes again by itself (a routine's activity).</summary>
    [Parameter] public bool Again { get; set; }

    /// <summary>The music for the next run, where a run going on by itself moves on (Hanon's course cycling keys).</summary>
    [Parameter] public Func<PlayMusic?>? NextMusic { get; set; }

    /// <summary>The hands asked for by the host, not kept as the piece's (a routine's recipe).</summary>
    [Parameter] public HandUse? AskHands { get; set; }

    /// <summary>The tempo asked for by the host, not kept as the piece's (a routine's recipe).</summary>
    [Parameter] public double? AskTempo { get; set; }

    /// <summary>The hands until the piece has its own kept: the host's (an exercise as it was last played, or its first hand).</summary>
    [Parameter] public HandUse? DefaultHands { get; set; }

    /// <summary>The tempo until the piece has its own kept: the host's (an exercise's as it was last played).</summary>
    [Parameter] public double? DefaultTempo { get; set; }

    /// <summary>Told when the hands change on the bar, and once as the piece opens: so the host's options follow them.</summary>
    [Parameter] public EventCallback<HandUse> HandsChanged { get; set; }

    /// <summary>Told when a tempo is set on the bar: so the host keeps it with its own.</summary>
    [Parameter] public EventCallback<double> TempoSet { get; set; }

    // Whether the host's panel was over the music when it was last given: one newly given closes About, as About closes it.
    private bool overGiven;

    /// <summary>Where the way back goes when the piece wasn't opened from a list: the host's own (the Exercises), by name and address.</summary>
    [Parameter] public string? BackName { get; set; }

    [Parameter] public string? BackRoute { get; set; }

    /// <summary>The hands a piece's hands are kept under, in Settings, for each piece: the host's screen reads them there too.</summary>
    public static string HandsKeyOf(string pieceId) => $"Library.Hands.{pieceId}";

    // The host's music as it was last taken, to tell when it gives another.
    private string? hostMusicTaken;

    /// <summary>Whether a run is playing now.</summary>
    public bool Playing => playing;

    /// <summary>The hands on the bar now.</summary>
    public HandUse HandsNow => HandOf(handStaff);

    /// <summary>The tempo on the bar now.</summary>
    public double TempoNow => tempo;

    /// <summary>The music a run plays now, from the bar it starts at: for a run going on by itself with the host's next (NextMusic).</summary>
    public PlayMusic? MusicNow => music;

    /// <summary>
    /// The host's music put on the stand at once, as it's given (another key, as a course moves on between runs), so the run that
    /// goes on by itself plays it: not left until the page is next drawn.
    /// </summary>
    public Task UseHostMusicAsync(string given) => TakeHostMusic(given);

    /// <summary>Stops a run, keeping what it played, before the host's screen goes (a routine's Next).</summary>
    public Task StopAndSaveAsync() => play?.StopAndSaveAsync() ?? Task.CompletedTask;

    // The words over the title: the host's, or the composer and the work.
    private string OwnKicker => HostKicker ?? string.Join(" · ", new[] { piece!.Composer, piece.Work }.Where(s => !string.IsNullOrEmpty(s)));

    // The host's panel and About share the music's place: the host's, newly given, closes About (About opening hides it).
    private void TakeOver()
    {
        var given = Over is not null;
        if (given && !overGiven) about = false;
        overGiven = given;
    }

    // The host's music, given again (another key, a variation, through the keys): read, and put in place of what's on the stand,
    // as another key is (Piece.Key.cs). Where the bars it was at are still there, it stays at them.
    private async Task TakeHostMusic(string? given)
    {
        if (given is null || given == hostMusicTaken || loading || piece is null) return;
        hostMusicTaken = given;
        if (playing && play is not null) await play.Stop();
        var read = await Task.Run(() => MeiReader.Read(given));
        (mei, score) = (given, read);
        expected = score.Expected();
        barStarts = score.BarStarts().GroupBy(b => b.Bar.Number).ToDictionary(g => g.Key, g => g.First().Start);
        twoHands = expected.Select(n => n.Staff).Distinct().Order().SequenceEqual([1, 2]);
        if (!twoHands) handStaff = null;
        (meiDocument, measureIds, outcome, waitedLoop) = (null, null, null, null);
        waited = [];
        ForgetMusic();
        if (loopTo is { } to && to > LastBar) loopTo = null;
        StartAt(barStarts.ContainsKey(from) ? from : FirstBar);
        // The owner's writing, done in one key, says so in another (Piece.Pen.cs).
        if (sheet is not null && HostKey is { } keys) await sheet.PenKey(keys.Now.Fifths);
    }

    // The host's music as the piece opens, in place of the piece's own, and what it asks a run to be.
    private (string? Mei, bool Hosted) HostOpening()
    {
        hostMusicTaken = HostMusic;
        return (HostMusic, HostMusic is not null);
    }

    // What a host asks a run to be, over the piece's own (not kept as them): its hands and tempo.
    private void TakeAsked()
    {
        if (AskHands is { } hands) handStaff = twoHands ? StaffOf(hands) : null;
        if (AskTempo is { } asked) tempo = Math.Clamp(asked, 20, 240);
    }

    // Practice straight away, for a host with no front: a session (or none, where the host keeps time), as it is.
    private async Task OpenInPractice()
    {
        if (!OpensInPractice || stage != Stage.Front || piece is null || score is null) return;
        if (Sessions) await StartPractice();
        else
        {
            stage = Stage.Practice;
            StartAt(from);
        }
    }
}
