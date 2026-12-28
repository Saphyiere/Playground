using Prima.Core.Routines;
using Prima.UI.Storage;

namespace Prima.UI.Routines;

/// <summary>Each activity keeps its own place. Opening a score, skipping it or stopping early leaves that place alone.</summary>
public sealed record RcmPractice(int Index = 0, int? Last = null)
{
    public static string Track(string revision, string activityId) => $"rcm:{revision}:{activityId}";

    public static async Task<RcmPractice> ReadAsync(PrimaStore store, string revision, string activityId) =>
        await store.GetTrackAsync<RcmPractice>(Track(revision, activityId)) ?? new();

    // Older copies describe calendar rotation. Keep a player's edits and show the current practice guidance.
    public static RcmLevel? LegacyLevel(RoutineDefinition routine) => routine.Own
        ? RcmTechnique.Levels.FirstOrDefault(l => routine.Summary.StartsWith($"What RCM's 2022 piano syllabus asks of {l.Name}'s technique (page {l.Page}), a key a day", StringComparison.Ordinal))
        : null;

    // The old picker saved a template as "own". Explicit copies made from the library retain the collection.
    internal static RcmLevel? Template(RoutineDefinition routine)
    {
        if (!routine.Own || routine.Collection is not null || routine.Items.Count == 0 || routine.Source is not null) return null;
        var level = RcmTechnique.Levels.FirstOrDefault(l => l.Title == routine.Title);
        if (level is null) return null;
        var items = level.Items.AsEnumerable();
        if (LegacyLevel(routine) == level)
            items = items.Where(i => i.Recipe.Id != "rcm-prep-a-broken" && i.Recipe.TargetId != "scale-parting");
        else if (routine.Summary != level.Summary) return null;
        return items.Select(i => (i.Recipe.Id, i.Recipe.Kind, i.Recipe.TargetId, i.Recipe.Minutes))
            .SequenceEqual(routine.Items.Select(i => (i.Recipe.Id, i.Recipe.Kind, i.Recipe.TargetId, i.Recipe.Minutes))) ? level : null;
    }

    /// <summary>Update only the original, unedited six opt-in templates. Their revisions and activity IDs retain the history.</summary>
    public static async Task UpgradeAsync(PrimaStore store)
    {
        foreach (var routine in await store.GetRoutineDefinitionsAsync())
        {
            if (routine.Superseded || LegacyLevel(routine) is not { } level || Template(routine) != level) continue;

            var items = level.Items;
            var request = routine.Request with { Minutes = items.Sum(i => i.Recipe.Minutes) };
            await store.SaveOwnRoutineAsync(routine with { Summary = level.Summary, Items = items, Request = request });
        }
    }
}
