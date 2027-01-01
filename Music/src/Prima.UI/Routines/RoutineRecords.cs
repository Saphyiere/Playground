using System.Text.Json.Serialization;
using Playground.AI.Assist;
using Prima.Core.Routines;

namespace Prima.UI.Routines;

public enum RoutineGenerationState { Queued, Running, Ready, Failed, Interrupted, Cancelled, Accepted }
public enum RoutineItemState { NotStarted, InProgress, Paused, Done, Skipped }

/// <summary>A saved request and its response. Dispatch is recorded before calling the selected provider.</summary>
public sealed record RoutineGenerationJob(string Id, int Revision, RoutineGenerationState State, DateTimeOffset Updated,
    RoutineRequest Request, PracticeEvidenceSnapshot Evidence, RoutineSource? Source, string Provider, string Model,
    RoutineDraft? Draft = null, IReadOnlyList<PreparedRoutineItem>? Prepared = null, string? Problem = null,
    bool Dispatched = false, Usage? Usage = null, InferenceResponse? Response = null, string? AcceptedRevision = null);

/// <summary>
/// A routine: one Claude made, accepted and kept as it was, with the exact generated music and source used to make it; or one of
/// your own, made from the exercises and changed as you like (its provider <see cref="Yours"/>), whose activities are played as you
/// last left each of them.
/// </summary>
public sealed record RoutineDefinition(string Id, string Revision, DateTimeOffset Accepted, string Title, string Summary,
    RoutineRequest Request, PracticeEvidenceSnapshot Evidence, RoutineSource? Source, string Provider, string Model,
    IReadOnlyList<PreparedRoutineItem> Items)
{
    /// <summary>The provider of a routine of your own.</summary>
    public const string Yours = "own";

    /// <summary>Whether it's one of your own.</summary>
    [JsonIgnore] public bool Own => Provider == Yours;
    public string? StandardKey { get; init; }
    public string? Collection { get; init; }
    public string? Stage { get; init; }
    public string? Prerequisite { get; init; }
    public bool Superseded { get; init; }
    [JsonIgnore] public bool BuiltIn => Provider == "prima";

    // A saved score from an accepted request can be practiced on its own. Catalogue choices already have cards.
    [JsonIgnore] public IEnumerable<PreparedRoutineItem> CustomExercises =>
        Own || BuiltIn || Superseded ? [] : Items.Where(i => i.Guide is null && i.Mei.Length > 0 && i.Recipe.Kind is "generated" or "excerpt");
}

/// <summary>
/// An activity's place in its routine's day. <see cref="Earlier"/> is the time already on it when the routine was started again that
/// day: its minutes count from there, and <see cref="ActiveSeconds"/> stays the day's whole time on it.
/// </summary>
public sealed record RoutineItemProgress(string ItemId, RoutineItemState State = RoutineItemState.NotStarted,
    double ActiveSeconds = 0, int CompletedPasses = 0, string? LastExecutionId = null, double Earlier = 0);

/// <summary>A day's progress belongs to one immutable revision; tomorrow starts fresh using the same definition.</summary>
public sealed record RoutineDay(string Id, string Revision, DateOnly Day, IReadOnlyList<RoutineItemProgress> Items);

/// <summary>
/// A run's identity is fixed before playing; its recipe is a snapshot, not the player's last-used settings. <see cref="Earlier"/> is
/// the time already on it when the routine was started again that day (Again, once every activity is done): this time through,
/// its minutes count from there.
/// </summary>
public sealed record RoutineExecution(string Id, string DayId, string Revision, string ItemId, DateOnly Day,
    PreparedRoutineItem Item, RoutineItemState State, double ActiveSeconds = 0, int CompletedPasses = 0, string? Feedback = null,
    double Earlier = 0);

public sealed record RoutineAdjustment(string ItemId, double CurrentTempo, double SuggestedTempo, int ComparableRuns, string Reason,
    int? SuggestedPreparationBeats = null, int? SuggestedStep = null, string? SuggestedMode = null);

/// <summary>An activity's time on a day it was opened: its routine, how long it was played, and how it stands.</summary>
public sealed record RoutineTime(string Revision, string ItemId, DateOnly Day, double Seconds, RoutineItemState State);

/// <summary>A run played in a routine: its routine and activity, the day, whether it was clean, and its tempo In time.</summary>
public sealed record RoutineRun(string Revision, string ItemId, DateOnly Day, DateTimeOffset At, bool Clean, double? Tempo);
