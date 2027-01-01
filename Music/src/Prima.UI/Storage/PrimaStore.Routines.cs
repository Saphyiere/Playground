using System.Globalization;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using Prima.Core.Routines;
using Prima.UI.Routines;

namespace Prima.UI.Storage;

public sealed partial class PrimaStore
{
    private const string RoutineSchema = """
        CREATE TABLE IF NOT EXISTS RoutineGeneration (Id TEXT PRIMARY KEY, Revision INTEGER NOT NULL, State INTEGER NOT NULL, Updated TEXT NOT NULL, Data TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS RoutineDefinition (Revision TEXT PRIMARY KEY, Accepted TEXT NOT NULL, Data TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS RoutineDay (Id TEXT PRIMARY KEY, Revision TEXT NOT NULL REFERENCES RoutineDefinition(Revision), Day TEXT NOT NULL, Data TEXT NOT NULL, UNIQUE(Revision, Day));
        CREATE TABLE IF NOT EXISTS RoutineExecution (Id TEXT PRIMARY KEY, DayId TEXT NOT NULL REFERENCES RoutineDay(Id), ItemId TEXT NOT NULL, Data TEXT NOT NULL, UNIQUE(DayId, ItemId));
        CREATE TABLE IF NOT EXISTS RoutineAttempt (Submission TEXT PRIMARY KEY, Execution TEXT NOT NULL REFERENCES RoutineExecution(Id), Attempt INTEGER NOT NULL REFERENCES Attempt(Id) ON DELETE CASCADE, UNIQUE(Attempt));
        """;

    private const string ActiveRoutineKey = "Routine.ActiveRevision";

    private static string RoutineJson<T>(T value) => JsonSerializer.Serialize(value, Json);
    private static T? ReadRoutine<T>(string? value) => value is null ? default : JsonSerializer.Deserialize<T>(value, Json);

    public Task<RoutineGenerationJob?> GetRoutineJobAsync(string id) => RunAsync(async c =>
        ReadRoutine<RoutineGenerationJob>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineGeneration WHERE Id = @id", new { id })));

    /// <summary>
    /// Every request that isn't a routine yet, newest first. All of them, not the last few updated: accepting a request updates it,
    /// so a few taken from all would let one still waiting drop off behind the routines accepted after it.
    /// </summary>
    public Task<List<RoutineGenerationJob>> GetRoutineJobsNotAcceptedAsync() => RunAsync(async c =>
        (await c.QueryAsync<string>("SELECT Data FROM RoutineGeneration WHERE State <> @accepted ORDER BY Updated DESC", new { accepted = (int)RoutineGenerationState.Accepted }))
            .Select(d => ReadRoutine<RoutineGenerationJob>(d)!).ToList());

    /// <summary>
    /// Takes a request off for good: one that isn't a routine and isn't being asked just now (waiting to be asked, or asking). False
    /// when there's no such request.
    /// </summary>
    public Task<bool> DeleteRoutineJobAsync(string id) => RunAsync(async c => await c.ExecuteAsync(
        "DELETE FROM RoutineGeneration WHERE Id=@id AND State NOT IN (@queued,@running,@accepted)",
        new { id, queued = (int)RoutineGenerationState.Queued, running = (int)RoutineGenerationState.Running, accepted = (int)RoutineGenerationState.Accepted }) == 1);

    public Task CreateRoutineJobAsync(RoutineGenerationJob job) => RunAsync(c => c.ExecuteAsync(
        "INSERT INTO RoutineGeneration(Id,Revision,State,Updated,Data) VALUES(@Id,@Revision,@state,@updated,@data)",
        new { job.Id, job.Revision, state = (int)job.State, updated = Iso(job.Updated), data = RoutineJson(job) }));

    public Task<bool> SaveRoutineJobAsync(RoutineGenerationJob job, int expectedRevision) => RunAsync(async c =>
    {
        if (job.Revision != expectedRevision + 1) throw new ArgumentException("Invalid routine revision.", nameof(job));
        return await c.ExecuteAsync("UPDATE RoutineGeneration SET Revision=@Revision,State=@state,Updated=@updated,Data=@data WHERE Id=@Id AND Revision=@expectedRevision AND State NOT IN (@cancelled,@accepted)",
            new { job.Id, job.Revision, state = (int)job.State, updated = Iso(job.Updated), data = RoutineJson(job), expectedRevision,
                cancelled = (int)RoutineGenerationState.Cancelled, accepted = (int)RoutineGenerationState.Accepted }) == 1;
    });

    public Task RecoverRoutineJobsAsync() => RunAsync(async c =>
    {
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        foreach (var data in await c.QueryAsync<string>("SELECT Data FROM RoutineGeneration WHERE State IN (@queued,@running)", new { queued = (int)RoutineGenerationState.Queued, running = (int)RoutineGenerationState.Running }, transaction))
        {
            var job = ReadRoutine<RoutineGenerationJob>(data)!;
            job = job with { Revision = job.Revision + 1, State = RoutineGenerationState.Interrupted, Updated = DateTimeOffset.UtcNow,
                Problem = job.Dispatched ? "The request was interrupted and may have been charged. Start a new request only when you are ready." : "The saved request was interrupted before sending." };
            if (job.Draft is { } received)
            {
                try { job = job with { State = RoutineGenerationState.Ready, Prepared = RoutineCompiler.Prepare(received, job.Request, job.Source), Problem = null }; }
                catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
                {
                    job = job with { State = RoutineGenerationState.Failed, Problem = error.Message };
                }
            }
            await c.ExecuteAsync("UPDATE RoutineGeneration SET Revision=@Revision,State=@state,Updated=@updated,Data=@data WHERE Id=@Id",
                new { job.Id, job.Revision, state = (int)job.State, updated = Iso(job.Updated), data = RoutineJson(job) }, transaction);
        }
        foreach (var data in await c.QueryAsync<string>("SELECT Data FROM RoutineExecution", transaction: transaction))
        {
            var execution = ReadRoutine<RoutineExecution>(data)!;
            if (execution.State == RoutineItemState.InProgress) await WriteRoutineExecutionAsync(c, execution with { State = RoutineItemState.Paused }, transaction);
        }
        await transaction.CommitAsync();
    });

    public Task<RoutineDefinition?> GetRoutineDefinitionAsync(string revision) => RunAsync(async c =>
        ReadRoutine<RoutineDefinition>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDefinition WHERE Revision=@revision", new { revision })));

    public Task<RoutineDefinition?> GetActiveRoutineAsync() => RunAsync(async c =>
        ReadRoutine<RoutineDefinition>(await c.QuerySingleOrDefaultAsync<string>("SELECT d.Data FROM RoutineDefinition d JOIN Setting s ON s.Value=d.Revision WHERE s.Key=@key", new { key = ActiveRoutineKey })));

    public Task DeactivateRoutineAsync() => SetSettingAsync(ActiveRoutineKey, null);

    /// <summary>Every routine accepted, newest first: each revision, an adjusted one too, is a routine of its own.</summary>
    public Task<List<RoutineDefinition>> GetRoutineDefinitionsAsync() => RunAsync(async c =>
        (await c.QueryAsync<string>("SELECT Data FROM RoutineDefinition ORDER BY Accepted DESC")).Select(d => ReadRoutine<RoutineDefinition>(d)!).ToList());

    /// <summary>
    /// The last day each routine had time played on one of its activities, by revision: an activity only opened, or skipped, wasn't
    /// practiced.
    /// </summary>
    public Task<Dictionary<string, DateOnly>> GetRoutineLastPracticedAsync() => RunAsync(async c =>
        (await c.QueryAsync<(string Revision, string Day, string Data)>("SELECT d.Revision, d.Day, e.Data FROM RoutineExecution e JOIN RoutineDay d ON d.Id = e.DayId"))
            .Where(r => ReadRoutine<RoutineExecution>(r.Data)!.ActiveSeconds > 0)
            .GroupBy(r => r.Revision)
            .ToDictionary(g => g.Key, g => g.Max(r => DateOnly.Parse(r.Day, CultureInfo.InvariantCulture))));

    /// <summary>Follows an accepted routine: Today uses it from now on, its progress today as it was if it was practiced today.</summary>
    public Task FollowRoutineAsync(string revision) => RunAsync(async c =>
    {
        if (await c.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM RoutineDefinition WHERE Revision=@revision", new { revision }) == 0)
            throw new InvalidOperationException("That routine isn't saved any more.");
        await c.ExecuteAsync("INSERT INTO Setting(Key,Value) VALUES(@key,@revision) ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value", new { key = ActiveRoutineKey, revision });
    });

    /// <summary>Only an explicitly accepted, prepared draft becomes active. An accepted revision is never overwritten.</summary>
    public Task<RoutineDefinition> AcceptRoutineAsync(string jobId) => RunAsync(async c =>
    {
        var job = ReadRoutine<RoutineGenerationJob>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineGeneration WHERE Id=@jobId", new { jobId })) ?? throw new InvalidOperationException("The routine request was not found.");
        if (job.AcceptedRevision is { } accepted)
            return ReadRoutine<RoutineDefinition>(await c.QuerySingleAsync<string>("SELECT Data FROM RoutineDefinition WHERE Revision=@accepted", new { accepted }))!;
        if (job.State != RoutineGenerationState.Ready || job.Draft is null || job.Prepared is not { Count: > 0 }) throw new InvalidOperationException("Review a valid prepared routine before accepting it.");
        var validated = RoutineCompiler.Prepare(job.Draft, job.Request, job.Source);
        if (RoutineJson(validated) != RoutineJson(job.Prepared)) throw new InvalidOperationException("The saved preview no longer matches the routine draft.");
        var definition = new RoutineDefinition(job.Id, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, job.Draft.Title, job.Draft.Summary,
            job.Request, job.Evidence, job.Source, job.Provider, job.Model, job.Prepared);
        var saved = job with { Revision = job.Revision + 1, State = RoutineGenerationState.Accepted, Updated = DateTimeOffset.UtcNow, AcceptedRevision = definition.Revision };
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await c.ExecuteAsync("INSERT INTO RoutineDefinition(Revision,Accepted,Data) VALUES(@Revision,@accepted,@data)", new { definition.Revision, accepted = Iso(definition.Accepted), data = RoutineJson(definition) }, transaction);
        await c.ExecuteAsync("INSERT INTO Setting(Key,Value) VALUES(@key,@value) ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value", new { key = ActiveRoutineKey, value = definition.Revision }, transaction);
        await c.ExecuteAsync("UPDATE RoutineGeneration SET Revision=@Revision,State=@state,Updated=@updated,Data=@data WHERE Id=@Id", new { saved.Id, saved.Revision, state = (int)saved.State, updated = Iso(saved.Updated), data = RoutineJson(saved) }, transaction);
        await transaction.CommitAsync();
        return definition;
    });

    /// <summary>
    /// Keeps a routine of your own as it now is: made, renamed, or its activities added, taken out, timed or put in another order.
    /// Each day it was practiced keeps the progress of the activities still in it, in the new order; one added starts not started.
    /// </summary>
    public Task SaveOwnRoutineAsync(RoutineDefinition routine) => RunAsync(async c =>
    {
        var before = ReadRoutine<RoutineDefinition>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDefinition WHERE Revision=@Revision", new { routine.Revision }));
        if (!routine.Own || before is { Own: false }) throw new InvalidOperationException("Only a routine of your own can be changed: Claude's are kept as they were accepted.");
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await c.ExecuteAsync("INSERT INTO RoutineDefinition(Revision,Accepted,Data) VALUES(@Revision,@accepted,@data) ON CONFLICT(Revision) DO UPDATE SET Data=excluded.Data",
            new { routine.Revision, accepted = Iso(routine.Accepted), data = RoutineJson(routine) }, transaction);
        foreach (var data in await c.QueryAsync<string>("SELECT Data FROM RoutineDay WHERE Revision=@Revision", new { routine.Revision }, transaction))
        {
            var day = ReadRoutine<RoutineDay>(data)!;
            var had = day.Items.ToDictionary(i => i.ItemId);
            day = day with { Items = [.. routine.Items.Select(i => had.GetValueOrDefault(i.Recipe.Id) ?? new RoutineItemProgress(i.Recipe.Id))] };
            await c.ExecuteAsync("UPDATE RoutineDay SET Data=@data WHERE Id=@Id", new { day.Id, data = RoutineJson(day) }, transaction);
        }
        await transaction.CommitAsync();
    });

    /// <summary>
    /// A routine of your own taken away, and Today's plan the standard one if it followed it. Its days go with it; the runs played in
    /// them stay, as runs of their exercises.
    /// </summary>
    public Task DeleteOwnRoutineAsync(string revision) => RunAsync(async c =>
    {
        var routine = ReadRoutine<RoutineDefinition>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDefinition WHERE Revision=@revision", new { revision }));
        if (routine is null) return;
        if (!routine.Own) throw new InvalidOperationException("Only a routine of your own can be taken away.");
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await c.ExecuteAsync("DELETE FROM RoutineAttempt WHERE Execution IN (SELECT e.Id FROM RoutineExecution e JOIN RoutineDay d ON d.Id=e.DayId WHERE d.Revision=@revision)", new { revision }, transaction);
        await c.ExecuteAsync("DELETE FROM RoutineExecution WHERE DayId IN (SELECT Id FROM RoutineDay WHERE Revision=@revision)", new { revision }, transaction);
        await c.ExecuteAsync("DELETE FROM RoutineDay WHERE Revision=@revision", new { revision }, transaction);
        await c.ExecuteAsync("DELETE FROM RoutineDefinition WHERE Revision=@revision", new { revision }, transaction);
        await c.ExecuteAsync("DELETE FROM Setting WHERE Key=@key AND Value=@revision", new { key = ActiveRoutineKey, revision }, transaction);
        await transaction.CommitAsync();
    });

    // Install the current built-ins without deleting earlier editions, their executions or the player's edits.
    public Task InstallLessonsAsync(IReadOnlyList<RoutineDefinition> lessons) => RunAsync(async c =>
    {
        await using var tx = (SqliteTransaction)await c.BeginTransactionAsync();
        var saved = (await c.QueryAsync<string>("SELECT Data FROM RoutineDefinition", transaction: tx))
            .Select(s => ReadRoutine<RoutineDefinition>(s)!).ToList();
        var seen = ReadRoutine<List<string>>(await c.QuerySingleOrDefaultAsync<string>("SELECT State FROM Track WHERE Name=@name", new { name = RoutineService.StandardTrack }, tx)) ?? [];
        var stars = ReadRoutine<List<string>>(await c.QuerySingleOrDefaultAsync<string>("SELECT State FROM Track WHERE Name='routine-stars'", transaction: tx)) ?? [];
        var active = await c.QuerySingleOrDefaultAsync<string>("SELECT Value FROM Setting WHERE Key=@key", new { key = ActiveRoutineKey }, tx);
        var today = Iso(DateOnly.FromDateTime(DateTime.Now));
        var starsChanged = false;
        var incoming = lessons.ToDictionary(r => r.StandardKey!);
        var removed = seen.ToHashSet();
        var installed = saved.Where(r => r.BuiltIn && !r.Superseded).Select(r => r.Revision).ToHashSet();
        foreach (var old in saved.Where(r => !r.Superseded && (r.Own || r.BuiltIn)))
        {
            var key = old.StandardKey;
            if (old.Own && RcmPractice.Template(old) is { } level)
                key = $"rcm-{level.Key}";
            else if (old.Own)
            {
                // The first twelve defaults had no StandardKey. Their summary and installation track identify
                // the source. A name alone could also belong to a player's own routine or an editable copy.
                if (old.Collection is not null || old.Source is not null) continue;
                var original = key is not null ? StandardRoutines.Legacy.FirstOrDefault(s => s.Key == key)
                    : StandardRoutines.Legacy.FirstOrDefault(s => seen.Contains(s.Key) && s.Purpose == old.Summary);
                if (original is null) continue;
                removed.Remove(original.Key);
                var untouched = old.Title == original.Title && old.Summary == original.Purpose &&
                    old.Items.All(i => i.Guide is null && i.Recipe.Kind is "exercise" or "drill") &&
                    old.Items.Select(i => (i.Recipe.TargetId, i.Recipe.Minutes)).SequenceEqual(original.Activities.Select(a => (a.Id, a.Minutes)));
                if (!untouched)
                {
                    if (key is not null)
                        await c.ExecuteAsync("UPDATE RoutineDefinition SET Data=@data WHERE Revision=@Revision",
                            new { old.Revision, data = RoutineJson(old with { StandardKey = null }) }, tx);
                    continue;
                }
                key = original.Key;
            }
            if (key is null) continue;
            var replacement = incoming.GetValueOrDefault(key);
            if (replacement?.Revision == old.Revision) continue;
            removed.Remove(key);

            // A paused ordinary routine still uses its old activity IDs for the rest of the day. Guided
            // versions stay accessible by revision and execution, without appearing alongside the replacement.
            var keep = false;
            if (replacement is not null && !installed.Contains(replacement.Revision) && old.Items.All(i => i.Guide is null))
            {
                var day = ReadRoutine<RoutineDay>(await c.QuerySingleOrDefaultAsync<string>(
                    "SELECT Data FROM RoutineDay WHERE Revision=@Revision AND Day=@today", new { old.Revision, today }, tx));
                keep = day is not null && day.Items.Any(i => i.LastExecutionId is not null) &&
                    day.Items.Any(i => i.State is not (RoutineItemState.Done or RoutineItemState.Skipped));
                if (keep) installed.Add(replacement.Revision);
            }
            var previous = old with { Provider = "prima", StandardKey = key, Superseded = !keep,
                Collection = old.Collection ?? replacement?.Collection, Stage = old.Stage ?? replacement?.Stage };
            if (previous != old)
                await c.ExecuteAsync("UPDATE RoutineDefinition SET Data=@data WHERE Revision=@Revision",
                    new { old.Revision, data = RoutineJson(previous) }, tx);
            if (keep) continue;

            if (active == old.Revision)
            {
                if (replacement is null) await c.ExecuteAsync("DELETE FROM Setting WHERE Key=@key", new { key = ActiveRoutineKey }, tx);
                else await c.ExecuteAsync("UPDATE Setting SET Value=@Revision WHERE Key=@key", new { replacement.Revision, key = ActiveRoutineKey }, tx);
            }
            var star = stars.IndexOf(old.Revision);
            if (star >= 0)
            {
                if (replacement is null) stars.RemoveAt(star);
                else stars[star] = replacement.Revision;
                starsChanged = true;
            }
            if (replacement is not null && key.StartsWith("rcm-", StringComparison.Ordinal))
                foreach (var item in replacement.Items)
                    await c.ExecuteAsync("INSERT OR IGNORE INTO Track(Name,State,UpdatedAt) SELECT @dest,State,UpdatedAt FROM Track WHERE Name=@source",
                        new { source = RcmPractice.Track(old.Revision, item.Recipe.Id), dest = RcmPractice.Track(replacement.Revision, item.Recipe.Id) }, tx);
        }
        // A previously installed default with no surviving copy was deleted by the player.
        foreach (var lesson in lessons.Where(r => !installed.Contains(r.Revision) && !removed.Contains(r.StandardKey!)))
            await c.ExecuteAsync("INSERT OR IGNORE INTO RoutineDefinition(Revision, Accepted, Data) VALUES(@Revision,@at,@data)",
                new { lesson.Revision, at = Iso(lesson.Accepted), data = RoutineJson(lesson) }, tx);
        if (starsChanged)
            await c.ExecuteAsync("UPDATE Track SET State=@state, UpdatedAt=@stamp WHERE Name='routine-stars'",
                new { state = RoutineJson(stars.Distinct().ToList()), stamp = Iso(DateTimeOffset.UtcNow) }, tx);
        await tx.CommitAsync();
    });

    /// <summary>Each routine activity's time on each day it was opened, for how the routines are going.</summary>
    public Task<List<RoutineTime>> GetRoutineTimesAsync() => RunAsync(async c =>
        (await c.QueryAsync<(string Revision, string Day, string Data)>("SELECT d.Revision, d.Day, e.Data FROM RoutineExecution e JOIN RoutineDay d ON d.Id = e.DayId"))
            .Select(r => (r.Revision, Day: DateOnly.Parse(r.Day, CultureInfo.InvariantCulture), Execution: ReadRoutine<RoutineExecution>(r.Data)!))
            .Select(r => new RoutineTime(r.Revision, r.Execution.ItemId, r.Day, r.Execution.ActiveSeconds, r.Execution.State)).ToList());

    /// <summary>Every run played in a routine: its routine and activity, the day, whether it was clean, and its tempo In time.</summary>
    public Task<List<RoutineRun>> GetRoutineRunsAsync() => RunAsync(async c =>
        (await c.QueryAsync<(string Revision, string ItemId, string Day, string At, long Clean, double? Tempo)>(
            "SELECT d.Revision, e.ItemId, d.Day, a.At, a.Clean, a.Tempo FROM RoutineAttempt r JOIN RoutineExecution e ON e.Id = r.Execution JOIN RoutineDay d ON d.Id = e.DayId JOIN Attempt a ON a.Id = r.Attempt " +
            "WHERE CASE WHEN json_valid(a.Measures) THEN COALESCE(json_extract(a.Measures, '$.stopped'), 0) ELSE 0 END = 0"))
            .Select(r => new RoutineRun(r.Revision, r.ItemId, DateOnly.Parse(r.Day, CultureInfo.InvariantCulture), DateTimeOffset.Parse(r.At, CultureInfo.InvariantCulture), r.Clean != 0, r.Tempo)).ToList());

    public Task<RoutineDay?> GetRoutineDayAsync(string id) => RunAsync(async c =>
        ReadRoutine<RoutineDay>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDay WHERE Id=@id", new { id })));

    /// <summary>A routine's day: the one Today follows, or another named by its revision, made the first time it's opened that day.</summary>
    public Task<RoutineDay?> GetOrCreateRoutineDayAsync(DateOnly day, string? revision = null) => RunAsync(async c =>
    {
        var definition = ReadRoutine<RoutineDefinition>(revision is null
            ? await c.QuerySingleOrDefaultAsync<string>("SELECT d.Data FROM RoutineDefinition d JOIN Setting s ON s.Value=d.Revision WHERE s.Key=@key", new { key = ActiveRoutineKey })
            : await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDefinition WHERE Revision=@revision", new { revision }));
        if (definition is null) return null;
        var existing = await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDay WHERE Revision=@Revision AND Day=@day", new { definition.Revision, day = Iso(day) });
        if (existing is not null) return ReadRoutine<RoutineDay>(existing);
        var progress = new RoutineDay(Guid.NewGuid().ToString("N"), definition.Revision, day, definition.Items.Select(i => new RoutineItemProgress(i.Recipe.Id)).ToArray());
        await c.ExecuteAsync("INSERT INTO RoutineDay(Id,Revision,Day,Data) VALUES(@Id,@Revision,@day,@data)", new { progress.Id, progress.Revision, day = Iso(day), data = RoutineJson(progress) });
        return progress;
    });

    public Task<RoutineExecution?> GetRoutineExecutionAsync(string id) => RunAsync(async c =>
        ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE Id=@id", new { id })));

    public Task<HashSet<long>> GetRoutineAttemptIdsAsync(string revision, string itemId) => RunAsync(async c =>
        (await c.QueryAsync<long>("SELECT a.Attempt FROM RoutineAttempt a JOIN RoutineExecution e ON e.Id=a.Execution JOIN RoutineDay d ON d.Id=e.DayId WHERE d.Revision=@revision AND e.ItemId=@itemId", new { revision, itemId })).ToHashSet());

    public Task<List<RoutineExecution>> GetRoutineExecutionsAsync(string revision) => RunAsync(async c =>
        (await c.QueryAsync<string>("SELECT e.Data FROM RoutineExecution e JOIN RoutineDay d ON d.Id=e.DayId WHERE d.Revision=@revision ORDER BY d.Day DESC", new { revision })).Select(d => ReadRoutine<RoutineExecution>(d)!).ToList());

    public Task SaveRoutineFeedbackAsync(string id, string feedback) => RunAsync(async c =>
    {
        if (feedback is not ("easy" or "right" or "hard")) throw new ArgumentException("Unsupported practice feedback.", nameof(feedback));
        var execution = ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE Id=@id", new { id })) ?? throw new InvalidOperationException("The routine execution was not found.");
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await WriteRoutineExecutionAsync(c, execution with { Feedback = feedback }, transaction);
        await transaction.CommitAsync();
    });

    public Task<RoutineExecution> BeginRoutineExecutionAsync(string dayId, string itemId, Func<PreparedRoutineItem, DateOnly, Task<PreparedRoutineItem>>? prepare = null) => RunAsync(async c =>
    {
        var day = ReadRoutine<RoutineDay>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineDay WHERE Id=@dayId", new { dayId })) ?? throw new InvalidOperationException("The practice day was not found.");
        var definition = ReadRoutine<RoutineDefinition>(await c.QuerySingleAsync<string>("SELECT Data FROM RoutineDefinition WHERE Revision=@Revision", new { day.Revision }))!;
        var item = definition.Items.SingleOrDefault(i => i.Recipe.Id == itemId) ?? throw new InvalidOperationException("The routine item was not found.");
        var existing = ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE DayId=@dayId AND ItemId=@itemId", new { dayId, itemId }));
        if (existing is null && prepare is not null && item.Guide is not null) item = await prepare(item, day.Day);
        // Taken up again, it's the activity as the routine has it now: one of your own may have changed since.
        if (existing?.Item.Guide is not null) item = existing.Item with { Repeat = item.Repeat };
        var execution = existing is null ? new RoutineExecution(Guid.NewGuid().ToString("N"), dayId, day.Revision, itemId, day.Day, item, RoutineItemState.InProgress) : existing with { Item = item };
        if (execution.State is RoutineItemState.NotStarted or RoutineItemState.Paused) execution = execution with { State = RoutineItemState.InProgress };
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await WriteRoutineExecutionAsync(c, execution, transaction);
        await transaction.CommitAsync();
        return execution;
    });

    /// <summary>Credit each submission once. Time is cumulative for the execution and cannot move backwards.</summary>
    public Task<long> RecordRoutineAttemptAsync(string executionId, string submissionId, AttemptRecord attempt, double totalActiveSeconds, int completedPasses = 0, bool? goalReached = null) => RunAsync(async c =>
    {
        if (string.IsNullOrWhiteSpace(submissionId) || !double.IsFinite(totalActiveSeconds) || totalActiveSeconds < 0 || completedPasses < 0) throw new ArgumentException("Invalid routine attempt.");
        var existing = await c.QuerySingleOrDefaultAsync<(string Execution, long Attempt)?>("SELECT Execution,Attempt FROM RoutineAttempt WHERE Submission=@submissionId", new { submissionId });
        if (existing is { } duplicate)
        {
            if (duplicate.Execution != executionId) throw new InvalidOperationException("The submission belongs to another routine execution.");
            return duplicate.Attempt;
        }
        var execution = ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE Id=@executionId", new { executionId })) ?? throw new InvalidOperationException("The routine execution was not found.");
        var a = attempt with { Id = 0, Day = execution.Day };
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        var id = await c.ExecuteScalarAsync<long>("""
            INSERT INTO Attempt(At,Day,Kind,Variant,SetId,Level,Tempo,Seed,Settings,Played,Beats,Measures,Headline,Clean,Looked)
            VALUES(@At,@Day,@Kind,@Variant,@SetId,@Level,@Tempo,@Seed,@Settings,@Played,@Beats,@Measures,@Headline,@Clean,@Looked); SELECT last_insert_rowid();
            """, new { At = Iso(a.At), Day = Iso(a.Day), a.Kind, a.Variant, a.SetId, a.Level, a.Tempo, a.Seed, a.Settings, a.Played, a.Beats, a.Measures, a.Headline, Clean = a.Clean ? 1 : 0, Looked = a.Looked is null ? (int?)null : a.Looked == true ? 1 : 0 }, transaction);
        await c.ExecuteAsync("INSERT INTO RoutineAttempt(Submission,Execution,Attempt) VALUES(@submissionId,@executionId,@id)", new { submissionId, executionId, id }, transaction);
        execution = execution with { ActiveSeconds = Math.Max(execution.ActiveSeconds, totalActiveSeconds), CompletedPasses = checked(execution.CompletedPasses + completedPasses) };
        var done = goalReached ?? (execution.ActiveSeconds - execution.Earlier >= execution.Item.Recipe.Minutes * 60);
        if (completedPasses > 0 && done && execution.State is not (RoutineItemState.Done or RoutineItemState.Skipped))
            execution = execution with { State = RoutineItemState.Done };
        await WriteRoutineExecutionAsync(c, execution, transaction);
        await transaction.CommitAsync();
        return id;
    });

    public Task CheckpointRoutineExecutionAsync(string id, double totalActiveSeconds, bool pause = false) => RunAsync(async c =>
    {
        if (!double.IsFinite(totalActiveSeconds) || totalActiveSeconds < 0) throw new ArgumentOutOfRangeException(nameof(totalActiveSeconds));
        var execution = ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE Id=@id", new { id })) ?? throw new InvalidOperationException("The routine execution was not found.");
        execution = execution with { ActiveSeconds = Math.Max(execution.ActiveSeconds, totalActiveSeconds), State = pause && execution.State == RoutineItemState.InProgress ? RoutineItemState.Paused : execution.State };
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await WriteRoutineExecutionAsync(c, execution, transaction);
        await transaction.CommitAsync();
    });

    /// <summary>Marks a routine's activity done, or skipped; done is practice finished (<see cref="Practiced"/>).</summary>
    public async Task CompleteRoutineExecutionAsync(string id, bool skipped = false)
    {
        await RunAsync(async c =>
        {
            var execution = ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE Id=@id", new { id })) ?? throw new InvalidOperationException("The routine execution was not found.");
            await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
            await WriteRoutineExecutionAsync(c, execution with { State = skipped ? RoutineItemState.Skipped : RoutineItemState.Done }, transaction);
            await transaction.CommitAsync();
        });
        if (!skipped) Practiced?.Invoke();
    }

    /// <summary>
    /// A routine's day through again, once every activity is done or skipped: each one it has opened is open once more, and its
    /// minutes count from where its clock stands. The day keeps its time and its runs.
    /// </summary>
    public Task RestartRoutineDayAsync(string dayId) => RunAsync(async c =>
    {
        var opened = (await c.QueryAsync<string>("SELECT Data FROM RoutineExecution WHERE DayId=@dayId", new { dayId })).Select(d => ReadRoutine<RoutineExecution>(d)!).ToList();
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        foreach (var execution in opened)
            await WriteRoutineExecutionAsync(c, execution with { State = RoutineItemState.NotStarted, Earlier = execution.ActiveSeconds }, transaction);
        await transaction.CommitAsync();
    });

    private static async Task WriteRoutineExecutionAsync(SqliteConnection c, RoutineExecution execution, SqliteTransaction? transaction = null)
    {
        var before = ReadRoutine<RoutineExecution>(await c.QuerySingleOrDefaultAsync<string>("SELECT Data FROM RoutineExecution WHERE Id=@Id", new { execution.Id }, transaction));
        var credited = Math.Max(0, execution.ActiveSeconds - (before?.ActiveSeconds ?? 0));
        await c.ExecuteAsync("INSERT INTO RoutineExecution(Id,DayId,ItemId,Data) VALUES(@Id,@DayId,@ItemId,@data) ON CONFLICT(Id) DO UPDATE SET Data=excluded.Data", new { execution.Id, execution.DayId, execution.ItemId, data = RoutineJson(execution) }, transaction);
        if (credited > 0) await c.ExecuteAsync("INSERT INTO PracticeDay(Day,Minutes) VALUES(@day,@minutes) ON CONFLICT(Day) DO UPDATE SET Minutes=Minutes+excluded.Minutes", new { day = Iso(execution.Day), minutes = credited / 60 }, transaction);
        var day = ReadRoutine<RoutineDay>(await c.QuerySingleAsync<string>("SELECT Data FROM RoutineDay WHERE Id=@DayId", new { execution.DayId }, transaction))!;
        day = day with { Items = day.Items.Select(i => i.ItemId == execution.ItemId ? new RoutineItemProgress(i.ItemId, execution.State, execution.ActiveSeconds, execution.CompletedPasses, execution.Id, execution.Earlier) : i).ToArray() };
        await c.ExecuteAsync("UPDATE RoutineDay SET Data=@data WHERE Id=@Id", new { day.Id, data = RoutineJson(day) }, transaction);
    }
}
