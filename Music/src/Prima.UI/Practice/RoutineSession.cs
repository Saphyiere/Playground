using System.Diagnostics;
using Prima.Core.Generation;
using Prima.Core.Routines;
using Prima.UI.Routines;
using Prima.UI.Storage;

namespace Prima.UI.Practice;

/// <summary>
/// One player's routine context. Attempt identities are allocated before playing and survive duplicate callbacks. Its clock is the
/// time on the activity: it counts from the activity opening, played or idle (a run stopped to read the music counts too), and
/// stops only while the activity is left or Prima is put away.
/// </summary>
public sealed class RoutineSession(RoutineService service)
{
    private readonly Stopwatch clock = new();
    private string submission = Guid.NewGuid().ToString("N");
    // A run under way, with its submission, from Start until it's recorded: the next Start after that is a new run.
    private bool started;
    private double baseline;

    /// <summary>What the routine's own page calls itself, for the way back to it.</summary>
    public const string PageName = "Routine";

    public RoutineExecution? Execution { get; private set; }

    /// <summary>The routine's own page; none outside a routine.</summary>
    public string? Page => Execution is { } open ? $"routines/{open.Revision}" : null;

    /// <summary>
    /// Where an activity's way back goes when no screen before it has a name (Prima opened on the activity): the routine's page in
    /// a routine, and the host's own list outside one. With a screen before it, the way back is that screen, by its name.
    /// </summary>
    public static (string Name, string Route) BackOf(RoutineSession? session, string name, string route) =>
        session?.Page is { } page ? (PageName, page) : (name, route);

    /// <summary>The activity open, in whichever routine.</summary>
    public RoutineItem? Activity => Execution?.Item.Recipe;
    public ExerciseOption? Option => Execution is null ? null : OwnRoutines.OptionOf(Execution.Item);

    /// <summary>
    /// Recipes from accepted plans, including their editable copies, supply the key, hands, mode, tempo and step.
    /// Ordinary routines select an Option and leave other settings to the player.
    /// </summary>
    public RoutineItem? Item => Fixed ? Activity : null;

    /// <summary>Whether the recipe is what's played and your own settings and progress are left as they were: Claude's routines.</summary>
    public bool Fixed { get; private set; }

    /// <summary>
    /// The selected RCM pattern. Repetitions on this screen all practice that same key and hand.
    /// </summary>
    public RcmToday? Rcm { get; private set; }
    public string? Problem { get; private set; }
    public DateOnly Day => Execution?.Day ?? DateOnly.FromDateTime(DateTime.Now);
    public bool IsRoutine { get; private set; }
    public ExerciseSet? Repeats { get; set; }
    public Func<Task>? NextActivity { get; set; }

    /// <summary>The time on the activity today, in seconds: what was kept before, and the clock's since.</summary>
    public double Seconds => baseline + clock.Elapsed.TotalSeconds;

    /// <summary>The time on the activity this time through the routine: the day's, less what was on it when the routine was started again.</summary>
    public double SecondsNow => Seconds - (Execution?.Earlier ?? 0);

    /// <summary>Whether the clock is counting: the activity open and Prima in front.</summary>
    public bool Counting => clock.IsRunning;

    public async Task<bool> LoadAsync(string? id, string? kind = null, string? target = null)
    {
        IsRoutine = !string.IsNullOrWhiteSpace(id);
        if (!IsRoutine) return true;
        if (Execution?.Id == id) return true;
        Execution = await service.GetExecutionAsync(id!);
        if (Execution is null || kind is not null && Activity?.Kind != kind || target is not null && Activity?.TargetId != target && Option?.TargetId != target)
        {
            Execution = null;
            Problem = "This routine activity is no longer available. Return to your routine to choose an activity.";
            return false;
        }
        var definition = await service.GetDefinitionAsync(Execution.Revision);
        Fixed = Execution.Item.Guide is not null || definition is null || !OwnRoutines.AsLeft(definition, Execution.Item.Recipe);
        Rcm = definition is not null && OwnRoutines.Rcm(definition, Execution.Item.Recipe) is { } activity
            ? activity.At((await RcmPractice.ReadAsync(service.Store, Execution.Revision, activity.Id)).Index) : null;
        baseline = Execution.ActiveSeconds;
        clock.Restart();
        return true;
    }

    /// <summary>A run starting: a submission of its own, and the clock counting if it had stopped.</summary>
    public void Start()
    {
        if (Execution is null) return;
        Resume();
        if (started) return;
        (submission, started) = (Guid.NewGuid().ToString("N"), true);
    }

    /// <summary>The clock counting again: the activity in front again after a pause.</summary>
    public void Resume()
    {
        if (Execution is not null && !clock.IsRunning) clock.Start();
    }

    public async Task<long> RecordAsync(AttemptRecord attempt, int passes = 0, bool fullPattern = true)
    {
        if (Execution is null) throw new InvalidOperationException("No routine activity is open.");
        // The time so far is kept with the run, and the clock counts on.
        var seconds = Seconds;
        (baseline, started) = (seconds, false);
        if (clock.IsRunning) clock.Restart();
        else clock.Reset();
        // A repeat goal takes the place of the clock. A whole round of keys ends only after its last key.
        var reached = Repeats?.Reached;
        if (Repeats?.Rule.After == AfterRepeat.NextKey) reached = false;
        var id = await service.RecordAttemptAsync(Execution.Id, submission, attempt with { Day = Day }, seconds, passes, reached);
        if (Rcm is { } rcm && passes > 0 && fullPattern && reached != false)
        {
            var place = new RcmPractice((rcm.Index + 1) % rcm.Activity.Count, rcm.Index);
            await service.Store.SaveTrackAsync(RcmPractice.Track(Execution.Revision, rcm.Activity.Id), place);
        }
        Execution = await service.GetExecutionAsync(Execution.Id) ?? Execution;
        return id;
    }

    public async Task PauseAsync()
    {
        if (Execution is null) return;
        clock.Stop();
        await service.CheckpointAsync(Execution.Id, Seconds, pause: true);
        Execution = await service.GetExecutionAsync(Execution.Id) ?? Execution;
        baseline = Execution.ActiveSeconds;
        clock.Reset();
    }

    public async Task CompleteAsync(bool skipped)
    {
        if (Execution is null) return;
        await PauseAsync();
        await service.CompleteAsync(Execution.Id, skipped);
        Execution = await service.GetExecutionAsync(Execution.Id) ?? Execution;
    }

    public async Task FeedbackAsync(string feedback)
    {
        if (Execution is null) return;
        await service.FeedbackAsync(Execution.Id, feedback);
        Execution = await service.GetExecutionAsync(Execution.Id) ?? Execution;
    }
}
