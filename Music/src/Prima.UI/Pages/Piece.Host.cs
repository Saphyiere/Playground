using Microsoft.AspNetCore.Components;
using Prima.Core.Generation;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.UI.Practice;
using Prima.UI.Storage;

namespace Prima.UI.Pages;

/// <summary>
/// The key a host writes its music in (an exercise's screen): the keys it can be written in, the one on the stand, the one it's
/// written in first (As written), and what each is called there. More's Key offers these in place
/// of moving the music, so it's the same key as the host's own.
/// </summary>
public sealed record HostKeys(IReadOnlyList<Key> Offered, Key Now, Key Own, Func<Key, string> Name);

/// <summary>
/// The piece's practice screen is practice mode for every screen that plays music from a score: a piece's own page uses all of it,
/// and a screen that hosts it (an exercise's) gives it the music to practise and its own options. Those it shows where it's told
/// and leaves to the host: what they do isn't practice mode's to know (the owner, 3 December 2026: "just showing buttons that
/// delegate options that the exercise delegates to"). So whatever practice mode has, a host's screen has too, now and later.
/// A host can give: the music (written from its own choices, given again as they change), the words over the title, its own in
/// the foot and in the practice settings, a key of its own on the bar in full screen, the settings' Key, About's words, a line over the stand,
/// how its runs are kept (a routine keeps its own), and what a run is asked to be (a routine's mode, hands and tempo). Unset, the
/// piece is the Library's, as it always was.
/// </summary>
public partial class Piece
{
    /// <summary>The music to practise, from the host (an exercise's, written as its options say); null: the piece's own.</summary>
    [Parameter] public string? HostMusic { get; set; }

    // A generated score lives on the stand and in saved attempts. It needs no imported file, Library row or position.
    [Parameter] public string? GeneratedTitle { get; set; }
    [Parameter] public Func<PlayOutcome, AttemptRecord, Task<long>>? SaveGenerated { get; set; }
    [Parameter] public bool InRoutine { get; set; }
    [Parameter] public bool RhythmOnly { get; set; }
    [Parameter] public Core.Timing.ClickStage? RhythmStage { get; set; }
    [Parameter] public bool AllowStart { get; set; } = true;
    [Parameter] public bool WholeLoop { get; set; }
    [Parameter] public RoutineSession? RepeatSession { get; set; }
    [Parameter] public string? RepeatId { get; set; }
    [Parameter] public bool ThroughKeys { get; set; }
    [Parameter] public bool JoinTonic { get; set; }
    [Parameter] public EventCallback NextStudy { get; set; }
    [Parameter] public RenderFragment? Supplement { get; set; }

    private ExerciseSet? Repeats => RepeatSession?.Repeats;
    private bool CanRotate => !ThroughKeys && RepeatSession?.Rcm is null && HostKey?.Offered.Count > 1 && HostKeyChanged.HasDelegate;
    private Exercise? Following => RepeatId is null || RepeatSession?.IsRoutine == true ? null : ExerciseSet.Next(RepeatId);
    private ExerciseSet? ActiveSet => stage == Stage.Practice && loopTo is null && FromFirstBar ? Repeats : null;
    private bool autoStart;
    private PlayMode? carryMode;
    private Key? firstKey;
    private Key? pendingKey;
    private Key? completedKey;
    private bool betweenRuns;

    private bool Rotating => CanRotate && ActiveSet?.Rule is { After: AfterRepeat.NextKey, Count: > 0 };
    private bool RunActive => playing || betweenRuns;
    private bool ShowKeyProgress => Rotating && RunActive && play?.Listening != true;

    // The cue and the actual change must use the same order, including the last key before the starting key.
    private Key? FollowingKey
    {
        get
        {
            if (!Rotating || HostKey is not { } keys) return null;
            var index = keys.Offered.ToList().IndexOf(keys.Now);
            if (index < 0) return null;
            var next = keys.Offered[(index + 1) % keys.Offered.Count];
            return next == firstKey ? null : next;
        }
    }

    private async Task CancelKeyChange()
    {
        (autoStart, betweenRuns, playing, pendingKey, completedKey) = (false, false, false, null, null);
        await PlayingChanged.InvokeAsync(false);
    }

    private async Task ToggleRepeat(bool on)
    {
        if (RunActive) return;
        if (on && loopTo is not null) await LoopOnBar(false);
        if (on && !FromFirstBar) StartAt(FirstBar);
        if (!on || Repeats is null) await SetRepeat(on ? new ExerciseRepeat(RepeatGoal.Continuous) : null);
    }

    private async Task SetRepeat(ExerciseRepeat? rule)
    {
        if (RepeatSession is null || RunActive) return;
        RepeatSession.Repeats = rule is null ? null : new ExerciseSet(rule, JoinTonic && !ThroughKeys);
        (firstKey, pendingKey, carryMode) = (null, null, null);
        if (!RepeatSession.IsRoutine) await Store.SaveTrackAsync($"repeat:{Id}", rule);
    }

    // The final performance has already been saved. A routine uses its normal Next action.
    private async Task GoalReached()
    {
        if (gone || ActiveSet is not { Reached: true } set || Keyboard.Name is null) return;
        if (Rotating && HostKey is { } keys)
        {
            firstKey ??= keys.Now;
            if (FollowingKey is not { } next)
            {
                firstKey = null;
                if (RepeatSession?.IsRoutine == true) await RepeatSession.CompleteAsync(false);
                return;
            }
            carryMode = set.Mode;
            completedKey = keys.Now;
            pendingKey = next;
            betweenRuns = true;
            await HostKeyChanged.InvokeAsync(next);
        }
        else if (set.Rule.After == AfterRepeat.NextExercise)
        {
            if (RepeatSession?.NextActivity is { } go) await go();
            else if (Following is { } next)
            {
                var route = NextStudy.HasDelegate ? Nav.Uri : next.Route ?? $"exercises/{next.Id}";
                Advance.Prepare(route, set.Rule, set.Mode);
                if (NextStudy.HasDelegate) await NextStudy.InvokeAsync();
                else Navigation.Replace(route);
            }
        }
    }

    public bool FromFirstBar => from == FirstBar;
    private double? appliedTempo;
    private HandUse? appliedHands;

    /// <summary>
    /// The piece as the host has it, kept in the Library as it opens if it isn't there yet (an exercise whose file isn't stored,
    /// or not yet): so it has a place for its runs, its marks and where it was left, as every piece has.
    /// </summary>
    [Parameter] public Prima.UI.Storage.PieceRecord? HostPiece { get; set; }

    /// <summary>What the host's screen is, over the title in place of the composer and work: an exercise's section, Hanon's course.</summary>
    [Parameter] public string? HostKicker { get; set; }

    // A variation can change while keeping the same piece, position and ink.
    [Parameter] public ExerciseOption? ExerciseOption { get; set; }

    /// <summary>The host's own on the foot's left, before the bars: an exercise's card.</summary>
    [Parameter] public RenderFragment? FootWhat { get; set; }

    /// <summary>The host's own on the foot's right, before the clocks: its way on (the next exercise, a routine's keys).</summary>
    [Parameter] public RenderFragment? FootOn { get; set; }

    /// <summary>The host's own on the bar while full screen takes the foot away: an exercise's key.</summary>
    [Parameter] public RenderFragment? BarKeys { get; set; }

    /// <summary>Exercise-specific choices alongside the key and repeat controls, in the practice settings' first section.</summary>
    [Parameter] public RenderFragment? ExerciseOptions { get; set; }

    /// <summary>What that section is called in the settings' list, in a word: "Exercise", "Sight-reading", "Drill".</summary>
    [Parameter] public string OptionsName { get; set; } = "Exercise";

    /// <summary>How the host's own choices are set, in a few words, for that section's line in the list: "Legato · Long–short".</summary>
    [Parameter] public string? OptionsNow { get; set; }

    // That section's line: the key, the host's own choices, the repeat.
    private string OwnNow() => string.Join(" · ", new[]
    {
        HostKey is { } keys ? keys.Name(keys.Now) : null,
        OptionsNow,
        RepeatSession is null ? null : Repeats?.Rule is not { } rule ? "Repeat off" : rule.Goal == RepeatGoal.Continuous ? "Repeat forever" : $"Repeat ×{rule.Count}",
    }.Where(word => !string.IsNullOrEmpty(word)));

    // Feedback's line in the list: the preset the settings make up.
    private string FeedbackNow => PrimaSettings.WayNames.FirstOrDefault(w => w.Way == Settings.Way).Name ?? "Custom";

    /// <summary>The host's own words in About: an exercise's how and what to notice.</summary>
    [Parameter] public RenderFragment? AboutHost { get; set; }

    /// <summary>A line over the stand, while there's one to say: what a routine's activity asks.</summary>
    [Parameter] public RenderFragment? Note { get; set; }

    /// <summary>The key, where the host writes the music in it: More's Key is then the host's.</summary>
    [Parameter] public HostKeys? HostKey { get; set; }

    [Parameter] public EventCallback<Key> HostKeyChanged { get; set; }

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

    /// <summary>Where the way back goes when the piece wasn't opened from a list: the host's own (the Exercises), by name and address.</summary>
    [Parameter] public string? BackName { get; set; }

    [Parameter] public string? BackRoute { get; set; }

    /// <summary>
    /// The host's own way back, where it isn't another address (Sight-read's front, on the same screen): asked in place of going
    /// anywhere, under the host's name for it (<see cref="BackName"/>).
    /// </summary>
    [Parameter] public EventCallback OnBack { get; set; }

    /// <summary>
    /// A run that starts by itself (Sight-read's look): the seconds until it, said on Play, and how much of the wait is over (0 to
    /// 1), drawn filling the key (<see cref="Components.PlayAlong.StartsIn"/>).
    /// </summary>
    [Parameter] public int? PlayIn { get; set; }

    [Parameter] public double PlayInShare { get; set; }

    /// <summary>
    /// What the piano plays along with a run In time, from the host (Sight-read's Duet at a one-hand level: a bass note a bar): each
    /// key, its beat from the music's first downbeat, and how many beats. A run from a later bar has what's left of it; a loop none.
    /// </summary>
    [Parameter] public IReadOnlyList<(int Midi, double Beat, double Beats)>? PianoPart { get; set; }

    /// <summary>The piano playing the other hand's part whenever one hand is chosen, asked by the host (Sight-read's Duet), whatever More says.</summary>
    [Parameter] public bool AskPlayAlong { get; set; }

    /// <summary>
    /// Read ahead: how much of the music shows ahead of the cursor while a run plays In time, in quarters, the rest covered
    /// (Sight-read's variant). Null: all of it shows.
    /// </summary>
    [Parameter] public double? ReadAhead { get; set; }

    /// <summary>Play's word where it would say Play: the host's ("Again", once Sight-read's passage has been read).</summary>
    [Parameter] public string? PlayWord { get; set; }

    /// <summary>
    /// Which of the piano's two keys presses Play between runs: "go", or "again" where the host's way on is the go by then
    /// (<see cref="Components.PlayAlong.StartPiano"/>).
    /// </summary>
    [Parameter] public string PlayPiano { get; set; } = "go";

    /// <summary>
    /// Whether a run is held to an exercise's goals as well as its notes and timing (what the music marks, chords and hands
    /// together, notes held their length): its review leads with the first of those it missed, and it isn't clean without them.
    /// Not for music read at sight.
    /// </summary>
    [Parameter] public bool ExerciseGoals { get; set; } = true;

    /// <summary>
    /// Whether a run's review gives a tempo to go again at (a notch faster after a clean run, slower after one wrong all through).
    /// Not for music read at sight: the next passage's tempo follows how this one went.
    /// </summary>
    [Parameter] public bool TempoAdvice { get; set; } = true;

    /// <summary>
    /// Whether a run goes again by itself where Settings say so (Repeat automatically). Not where the music is new each time
    /// (Sight-read): there the way on is the next passage.
    /// </summary>
    [Parameter] public bool RunsAgain { get; set; } = true;

    /// <summary>Told each time the music on the stand has been drawn whole: a host that times a look at it starts there.</summary>
    [Parameter] public EventCallback Drawn { get; set; }

    /// <summary>Whether the music the host gave last is on the stand with a run ready to play from it: read, on the bar, and drawn.</summary>
    public bool Ready => !loading && HostMusic is not null && ReferenceEquals(mei, HostMusic) && play is not null && ReferenceEquals(play.Music, music) && Playable;

    /// <summary>Whether something covers the music (the practice settings, About, What's this, the pen): a host timing a look at it waits.</summary>
    public bool Covered => settingsOpen || about || explain || penOn;

    /// <summary>
    /// Listen, asked by the host: the piano plays the music once, nothing judged (Sight-read's Hear first). Whether it started:
    /// with no piano that takes notes it doesn't.
    /// </summary>
    public Task<bool> ListenAsync() => play?.Listen(music) ?? Task.FromResult(false);

    /// <summary>
    /// Only the music's opening shown, so many quarters of it, until a run plays (Read ahead's look); with none given, all of it
    /// again.
    /// </summary>
    public Task ShowOpeningAsync(double? quarters) => sheet is null ? Task.CompletedTask : quarters is { } opening ? sheet.ShowOpening(opening) : sheet.StopCursor();

    // The host told the music is drawn, without the sheet waiting for what the host does then.
    private void TellDrawn()
    {
        if (Drawn.HasDelegate) _ = InvokeAsync(() => Drawn.InvokeAsync());
    }

    // What the host asked the run's music to have, as it was last made with them.
    private (bool Along, IReadOnlyList<(int Midi, double Beat, double Beats)>? Part, double? Ahead) appliedExtras;

    private bool PlaysAlong => playAlong || AskPlayAlong;

    /// <summary>The hands a piece's hands are kept under, in Settings, for each piece: the host's screen reads them there too.</summary>
    public static string HandsKeyOf(string pieceId) => $"Library.Hands.{pieceId}";

    // The host's music as it was last taken, to tell when it gives another.
    private string? hostMusicTaken;

    /// <summary>Whether a run is playing now.</summary>
    public bool Playing => playing;

    /// <summary>The hands on the bar now.</summary>
    public HandUse HandsNow => HandOf(HostMusic is not null && !twoHands && expected.Count > 0 ? expected[0].Staff : handStaff);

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
    /// <summary>
    /// Play, asked by the host (a look's end): with the music on the stand as it stands now, which the bar may not have been
    /// given yet.
    /// </summary>
    public Task<bool> StartRunAsync() => play?.Start(music) ?? Task.FromResult(false);

    // The words over the title: the host's, or the composer and the work.
    private string OwnKicker => HostKicker ?? string.Join(" · ", new[] { piece!.Composer, piece.Work }.Where(s => !string.IsNullOrEmpty(s)));

    // The host's music, given again (another key, a variation, through the keys): read, and put in place of what's on the stand,
    // as another key is (Piece.Key.cs). Where the bars it was at are still there, it stays at them.
    private async Task TakeHostMusic(string? given)
    {
        if (given is null || loading || piece is null) return;
        // A host's name for its music can change with it (Sight-read's passages): the piece on the stand is called what it says now.
        if (GeneratedTitle is { } title && piece.Title != title) piece = piece with { Title = title };
        if (given == hostMusicTaken)
        {
            if (GeneratedTitle is not null && !playing && (appliedHands != AskHands || appliedTempo != AskTempo || appliedExtras != (AskPlayAlong, PianoPart, ReadAhead)))
            {
                TakeAsked();
                StartAt(from);
            }
            return;
        }
        if (playing && play is not null) await play.StopAndSaveAsync();
        hostMusicTaken = given;
        var read = await Task.Run(() => MeiReader.Read(given));
        if (given != hostMusicTaken) return;
        // The old sheet may still report progress while the host is saving the new choice.
        // Arm playback only when the requested score replaces it.
        if (pendingKey is { } next && HostKey?.Now == next) (autoStart, drawing) = (true, null);
        pendingKey = null;
        if (Repeats is { } set)
        {
            var rule = set.Rule;
            if (!CanRotate && rule.After == AfterRepeat.NextKey) rule = rule with { After = AfterRepeat.Stop };
            RepeatSession!.Repeats = new ExerciseSet(rule, JoinTonic && !ThroughKeys);
            if (!autoStart) (firstKey, carryMode) = (null, null);
        }
        (mei, score) = (given, read);
        expected = score.Expected();
        barStarts = score.BarStarts().GroupBy(b => b.Bar.Number).ToDictionary(g => g.Key, g => g.First().Start);
        twoHands = expected.Select(n => n.Staff).Distinct().Order().SequenceEqual([1, 2]);
        if (!twoHands) handStaff = null;
        (meiDocument, measureIds, outcome, waitedLoop, lastFigure, previousFigure) = (null, null, null, null, null, null);
        waited = [];
        ForgetMusic();
        if (GeneratedTitle is not null)
        {
            inkId = $"{Id}:{Core.Routines.RoutineCompiler.SourceRevision(given)}";
            (loopTo, seen, page, y, latestRun) = (null, null, 1, 0, null);
            TakeAsked();
            StartAt(FirstBar);
            return;
        }
        if (loopTo is { } to && to > LastBar) loopTo = null;
        StartAt(barStarts.ContainsKey(from) ? from : FirstBar);
        // The owner's writing, done in one key, says so in another (Piece.Pen.cs).
        if (sheet is not null && HostKey is { } keys) await sheet.PenKey(keys.Now.Fifths);
    }

    // The host's music as the piece opens, in place of the piece's own, and what it asks a run to be.
    private (string? Mei, bool Hosted) HostOpening()
    {
        hostMusicTaken = HostMusic;
        if (GeneratedTitle is not null && HostMusic is not null)
            inkId = $"{Id}:{Core.Routines.RoutineCompiler.SourceRevision(HostMusic)}";
        return (HostMusic, HostMusic is not null);
    }

    // What a host asks a run to be, over the piece's own (not kept as them): its hands and tempo.
    private void TakeAsked()
    {
        if (AskHands is { } hands && (GeneratedTitle is null || hands != appliedHands || !twoHands)) handStaff = twoHands ? StaffOf(hands) : null;
        if (AskTempo is { } asked && asked != appliedTempo) tempo = Math.Clamp(asked, 20, 240);
        (appliedHands, appliedTempo) = (AskHands, AskTempo);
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
            if (WholeLoop && !autoStart) SetLoop(LastBar);
        }
    }
}
