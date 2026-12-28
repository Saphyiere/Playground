using System.Text.Json;
using Prima.Core.Generation;
using Prima.Core.Routines;

namespace Prima.UI.Routines;

/// <summary>Standard routines use the same catalogue entries and players as the + on an exercise card.</summary>
public static class BuiltInRoutines
{
    public static IReadOnlyList<RoutineDefinition> All { get; } = Build();

    private static List<RoutineDefinition> Build()
    {
        List<RoutineDefinition> routines = [];

        void Add(string key, string title, string summary, string collection, string stage, IReadOnlyList<PreparedRoutineItem> items)
        {
            var revision = RoutineCompiler.SourceRevision(JsonSerializer.Serialize(new { title, summary, collection, stage, items }));
            var date = DateTimeOffset.UnixEpoch.AddSeconds(-routines.Count);
            routines.Add(new(key, $"standard-{key}-{revision[..12]}", date, title, summary,
                new(items.Sum(i => i.Recipe.Minutes), summary), new(date, []), null, "prima", "", items)
                { StandardKey = key, Collection = collection, Stage = stage });
        }

        foreach (var routine in StandardRoutines.All)
        {
            var collection = routine.Key switch
            {
                "hanon-focus" => "Hanon",
                "beginner-daily" or "intermediate-daily" or "advanced-daily" or "light-day" => "Daily",
                "quick-warm-up" or "concert-warm-up" or "short-concert-warm-up" => "Warm-ups",
                _ => "Technique",
            };
            var level = routine.Level switch
            {
                "beginner" => "Beginner", "intermediate" => "Intermediate", "advanced" => "Advanced", _ => "Any level",
            };
            var items = routine.Activities.Select((step, index) =>
            {
                var option = ExerciseCatalogue.Option(step.Id) ?? throw new InvalidOperationException($"Unknown variation {step.Id} in {routine.Key}.");
                return OwnRoutines.Activity(option, step.Minutes, $"{routine.Key}-{index + 1}");
            }).ToList();
            Add(routine.Key, routine.Title, routine.Purpose, collection, level, items);
        }

        foreach (var level in RcmTechnique.Levels)
            Add($"rcm-{level.Key}", level.Title, level.Summary, "RCM", level.Name, level.Items);

        return routines;
    }
}
