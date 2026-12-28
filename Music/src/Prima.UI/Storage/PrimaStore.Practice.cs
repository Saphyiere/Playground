using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using Prima.Core.Music;
using Prima.Core.Practice;

namespace Prima.UI.Storage;

/// <summary>
/// One attempt: a passage, a rhythm, a technique run or a drill set. It keeps its settings, the seed (or piece and bars), the notes
/// played and the beat times (both in ms from beat 0), and the measures worked out from them, so a result can be worked out again
/// if the scoring changes.
/// </summary>
public sealed record AttemptRecord(long Id, DateTimeOffset At, DateOnly Day, string Kind, string? Variant, string? SetId, int? Level, double? Tempo, long? Seed, string? Settings, string Played, string? Beats, string Measures, double? Headline, bool Clean, bool? Looked);

/// <summary>
/// How often something has been done: its attempts' kind, what was played where they're counted for each thing (an exercise's
/// id), the times, the days, the last day, and the fastest tempo of a clean run In time.
/// </summary>
public sealed record DoneRecord(string Kind, string? SetId, int Times, int Days, DateOnly Last, double? CleanTempo);

/// <summary>A practiced day: its minutes, the plan made for it, the steps done, and the five-minute plan.</summary>
public sealed record DayRecord(DateOnly Day, double Minutes, string? Plan, string StepsDone, bool ShortDone);

/// <summary>
/// A practice session on a piece: when it started, its clock as last kept (playing and idle time, whether it's paused, when
/// something was last played), the way it was practiced ("simple", "standard", "hands-on", or "custom" for a mix of their
/// settings), and when it finished, if it has.
/// </summary>
public sealed record PracticeSession(long Id, string Piece, DateTimeOffset Started, TimeSpan Playing, TimeSpan Idle, bool Paused, DateTimeOffset LastPlayed, string Way, DateTimeOffset? Finished);

public sealed partial class PrimaStore
{
    private const string PracticeSchema = """
        CREATE TABLE IF NOT EXISTS Track (
            Name TEXT PRIMARY KEY,
            State TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS NoteCard (
            Clef INTEGER NOT NULL,
            Midi INTEGER NOT NULL,
            Box INTEGER NOT NULL,
            Due TEXT NOT NULL,
            Introduced TEXT NOT NULL,
            LastSeen TEXT,
            PRIMARY KEY (Clef, Midi)
        );
        CREATE TABLE IF NOT EXISTS NoteAnswer (
            Id INTEGER PRIMARY KEY,
            At TEXT NOT NULL,
            Clef INTEGER NOT NULL,
            Midi INTEGER NOT NULL,
            Played INTEGER,
            Right INTEGER NOT NULL,
            ResponseMs REAL NOT NULL,
            Drill TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Attempt (
            Id INTEGER PRIMARY KEY,
            At TEXT NOT NULL,
            Day TEXT NOT NULL,
            Kind TEXT NOT NULL,
            Variant TEXT,
            SetId TEXT,
            Level INTEGER,
            Tempo REAL,
            Seed INTEGER,
            Settings TEXT,
            Played TEXT NOT NULL,
            Beats TEXT,
            Measures TEXT NOT NULL,
            Headline REAL,
            Clean INTEGER NOT NULL,
            Looked INTEGER
        );
        CREATE INDEX IF NOT EXISTS AttemptByDay ON Attempt (Day, Kind);
        CREATE TABLE IF NOT EXISTS PracticeDay (
            Day TEXT PRIMARY KEY,
            Minutes REAL NOT NULL DEFAULT 0,
            Plan TEXT,
            StepsDone TEXT NOT NULL DEFAULT '',
            ShortDone INTEGER NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS PracticeSession (
            Id INTEGER PRIMARY KEY,
            Piece TEXT NOT NULL,
            Started TEXT NOT NULL,
            Playing REAL NOT NULL DEFAULT 0,
            Idle REAL NOT NULL DEFAULT 0,
            Paused INTEGER NOT NULL DEFAULT 0,
            LastPlayed TEXT NOT NULL,
            Way TEXT NOT NULL,
            Finished TEXT
        );
        CREATE INDEX IF NOT EXISTS SessionByPiece ON PracticeSession (Piece, Started);
        """;

    /// <summary>Tuples and records with fields, as JSON.</summary>
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    private static string Iso(DateOnly day) => day.ToString("O", CultureInfo.InvariantCulture);

    private static string Iso(DateTimeOffset at) => at.ToString("O", CultureInfo.InvariantCulture);

    /// <summary>A track's state (reading, rhythm, each drill, each scale and arpeggio), or null if it hasn't started.</summary>
    public Task<T?> GetTrackAsync<T>(string name) => RunAsync(async c =>
    {
        var json = await c.QuerySingleOrDefaultAsync<string>("SELECT State FROM Track WHERE Name = @name", new { name });
        return json is null ? default : JsonSerializer.Deserialize<T>(json, Json);
    });

    public Task<Dictionary<string, string>> GetTracksAsync(string prefix) => RunAsync(async c =>
        (await c.QueryAsync<(string Name, string State)>("SELECT Name, State FROM Track WHERE Name LIKE @like", new { like = prefix + "%" })).ToDictionary(t => t.Name, t => t.State));

    public Task SaveTrackAsync<T>(string name, T state) => RunAsync(c => c.ExecuteAsync(
        "INSERT INTO Track (Name, State, UpdatedAt) VALUES (@name, @state, @at) ON CONFLICT (Name) DO UPDATE SET State = excluded.State, UpdatedAt = excluded.UpdatedAt",
        new { name, state = JsonSerializer.Serialize(state, Json), at = Iso(DateTimeOffset.Now) }));

    public Task<List<NoteCard>> GetCardsAsync() => RunAsync(async c => (await c.QueryAsync<(long Clef, long Midi, long Box, string Due, string Introduced, string? LastSeen)>("SELECT Clef, Midi, Box, Due, Introduced, LastSeen FROM NoteCard"))
        .Select(r => new NoteCard((Clef)r.Clef, (int)r.Midi, (int)r.Box, DateOnly.Parse(r.Due, CultureInfo.InvariantCulture), DateOnly.Parse(r.Introduced, CultureInfo.InvariantCulture), r.LastSeen is null ? null : DateOnly.Parse(r.LastSeen, CultureInfo.InvariantCulture))).ToList());

    /// <summary>Saves a card and its answer, as one piece of work.</summary>
    public Task SaveAnswerAsync(NoteCard card, NoteAnswer answer, int? played, string drill) => RunAsync(async c =>
    {
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await c.ExecuteAsync("INSERT INTO NoteCard (Clef, Midi, Box, Due, Introduced, LastSeen) VALUES (@Clef, @Midi, @Box, @Due, @Introduced, @LastSeen) ON CONFLICT (Clef, Midi) DO UPDATE SET Box = excluded.Box, Due = excluded.Due, LastSeen = excluded.LastSeen",
            new { Clef = (int)card.Clef, card.Midi, card.Box, Due = Iso(card.Due), Introduced = Iso(card.Introduced), LastSeen = card.LastSeen is { } seen ? Iso(seen) : null }, transaction);
        await c.ExecuteAsync("INSERT INTO NoteAnswer (At, Clef, Midi, Played, Right, ResponseMs, Drill) VALUES (@At, @Clef, @Midi, @played, @Right, @ResponseMs, @drill)",
            new { At = Iso(answer.At), Clef = (int)answer.Clef, answer.Midi, played, Right = answer.Right ? 1 : 0, answer.ResponseMs, drill }, transaction);
        await transaction.CommitAsync();
    });

    public Task<List<NoteAnswer>> GetAnswersAsync(DateTimeOffset since) => RunAsync(async c => (await c.QueryAsync<(string At, long Clef, long Midi, long Right, double ResponseMs)>("SELECT At, Clef, Midi, Right, ResponseMs FROM NoteAnswer WHERE At >= @since", new { since = Iso(since) }))
        .Select(r => new NoteAnswer(DateTimeOffset.Parse(r.At, CultureInfo.InvariantCulture), (Clef)r.Clef, (int)r.Midi, r.Right == 1, r.ResponseMs)).ToList());

    public Task<long> AddAttemptAsync(AttemptRecord a) => RunAsync(c => c.ExecuteScalarAsync<long>(
        "INSERT INTO Attempt (At, Day, Kind, Variant, SetId, Level, Tempo, Seed, Settings, Played, Beats, Measures, Headline, Clean, Looked) VALUES (@At, @Day, @Kind, @Variant, @SetId, @Level, @Tempo, @Seed, @Settings, @Played, @Beats, @Measures, @Headline, @Clean, @Looked); SELECT last_insert_rowid();",
        new { At = Iso(a.At), Day = Iso(a.Day), a.Kind, a.Variant, a.SetId, a.Level, a.Tempo, a.Seed, a.Settings, a.Played, a.Beats, a.Measures, a.Headline, Clean = a.Clean ? 1 : 0, Looked = a.Looked is null ? (int?)null : a.Looked.Value ? 1 : 0 }));

    /// <summary>Attempts since a day, of the given kinds (all kinds if none given), oldest first.</summary>
    public Task<List<AttemptRecord>> GetAttemptsAsync(DateOnly since, params string[] kinds) => RunAsync(async c =>
    {
        var rows = await c.QueryAsync<(long Id, string At, string Day, string Kind, string? Variant, string? SetId, long? Level, double? Tempo, long? Seed, string? Settings, string Played, string? Beats, string Measures, double? Headline, long Clean, long? Looked)>(
            "SELECT Id, At, Day, Kind, Variant, SetId, Level, Tempo, Seed, Settings, Played, Beats, Measures, Headline, Clean, Looked FROM Attempt WHERE Day >= @since ORDER BY At", new { since = Iso(since) });
        return rows.Where(r => kinds.Length == 0 || kinds.Contains(r.Kind)).Select(r => new AttemptRecord(r.Id, DateTimeOffset.Parse(r.At, CultureInfo.InvariantCulture), DateOnly.Parse(r.Day, CultureInfo.InvariantCulture), r.Kind, r.Variant, r.SetId, (int?)r.Level, r.Tempo, r.Seed, r.Settings, r.Played, r.Beats, r.Measures, r.Headline, r.Clean == 1, r.Looked is null ? null : r.Looked == 1)).ToList();
    });

    // A stand can show a variation or a short score independent of the Library. Keep it once with practice data, keyed
    // by its exact notation. The record outlives a routine's deletion and follows practice backups and resets.
    public Task<string> KeepRunScoreAsync(string mei) => RunAsync(async c =>
    {
        var revision = Core.Routines.RoutineCompiler.SourceRevision(mei);
        var name = $"run-score:{revision}";
        if (await c.ExecuteScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM Track WHERE Name = @name)", new { name })) return revision;
        using var bytes = new MemoryStream();
        using (var gzip = new GZipStream(bytes, CompressionLevel.Fastest, leaveOpen: true)) gzip.Write(Encoding.UTF8.GetBytes(mei));
        await c.ExecuteAsync("INSERT OR IGNORE INTO Track (Name, State, UpdatedAt) VALUES (@name, @state, @at)",
            new { name, state = JsonSerializer.Serialize(bytes.ToArray()), at = Iso(DateTimeOffset.Now) });
        return revision;
    });

    public async Task<string?> GetRunScoreAsync(string revision)
    {
        if (await GetTrackAsync<byte[]>($"run-score:{revision}") is not { } bytes) return null;
        using var reader = new StreamReader(new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress));
        return await reader.ReadToEndAsync();
    }

    /// <summary>The runs on one piece or all pieces, with routine activities on the full history screen only.</summary>
    public Task<List<(string Piece, PieceRun Run)>> GetPieceRunsAsync(string? piece = null, bool includeActivities = false, long? runId = null) => RunAsync(async c =>
    {
        var rows = await c.QueryAsync<(long Id, string SetId, string At, string Day, string? Variant, double? Tempo, string Measures, string Kind)>(
            """
            WITH Runs AS (
                SELECT Id, SetId, At, Day, Variant, Tempo, Measures, Kind,
                       CASE WHEN json_valid(Measures) THEN json_extract(Measures, '$.practiceId') END AS PracticeId
                FROM Attempt
                WHERE (@runId IS NULL OR Id = @runId)
                  AND (Kind = 'piece' OR @includeActivities OR @piece LIKE 'drill-%' OR @piece LIKE 'generated-%')
            )
            SELECT Id, COALESCE(PracticeId, SetId) AS SetId, At, Day, Variant, Tempo, Measures, Kind FROM Runs
            WHERE (Kind = 'piece' OR (@includeActivities AND (Kind = 'routine-generated' OR PracticeId IS NOT NULL))
                   OR PracticeId = @piece)
              AND COALESCE(PracticeId, SetId) IS NOT NULL AND (@piece IS NULL OR COALESCE(PracticeId, SetId) = @piece) ORDER BY At
            """, new { piece, includeActivities, runId });
        return rows.Select(r =>
        {
            // The measures as a run kept them: In time's or Wait for me's, with where it started and whether it was stopped.
            using var kept = JsonDocument.Parse(r.Measures);
            var measures = kept.RootElement;
            int Count(string name) => measures.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : 0;
            var inTime = measures.TryGetProperty("timed", out var playedInTime) ? playedInTime.ValueKind == JsonValueKind.True : r.Variant == "in time";
            var right = inTime ? Count("right") : Count("rightFirstTime");
            var notes = inTime ? right + Count("wrong") + Count("missed") : Count("notes");
            var hands = measures.TryGetProperty("hands", out var hand) ? hand.GetString() ?? "both" : "both";
            // Earlier versions saved the default "both" for single-staff exercises. The old
            // pedal score used only the upper staff. New two-staff takes have lower-note marks.
            if (hands == "both" && r.SetId is "exercise-waltz" or "exercise-alberti") hands = "left";
            if (hands == "both" && r.SetId == "exercise-pedal-changes" && measures.TryGetProperty("marks", out var marks) && marks.ValueKind == JsonValueKind.Object
                && marks.TryGetProperty("right", out var hits) && hits.ValueKind == JsonValueKind.Array
                && marks.TryGetProperty("other", out var rest) && rest.ValueKind == JsonValueKind.Array)
            {
                var ids = hits.EnumerateArray().Concat(rest.EnumerateArray().Where(h => h.ValueKind == JsonValueKind.Array && h.GetArrayLength() > 0).Select(h => h[0]));
                if (ids.Any() && ids.All(id => id.ValueKind == JsonValueKind.String && id.GetString()!.StartsWith('r'))) hands = "right";
            }
            var from = measures.TryGetProperty("from", out _) ? Count("from") : 1;
            var stopped = measures.TryGetProperty("stopped", out var early) && early.ValueKind == JsonValueKind.True;
            var share = inTime && measures.TryGetProperty("inTime", out var accuracy) && accuracy.ValueKind == JsonValueKind.Number ? accuracy.GetDouble() : (double?)null;
            var bar = measures.TryGetProperty("bar", out var at) && at.ValueKind == JsonValueKind.Number ? at.GetInt32() : (int?)null;
            // Round a loop: its last bar, and each pass played to its end, with what went wrong in each of its bars.
            var to = measures.TryGetProperty("to", out var last) && last.ValueKind == JsonValueKind.Number ? last.GetInt32() : (int?)null;
            List<PiecePass> passes = measures.TryGetProperty("passes", out var each) && each.ValueKind == JsonValueKind.Array
                ? [.. each.EnumerateArray().Select(p => new PiecePass(p.GetProperty("right").GetInt32(), p.GetProperty("notes").GetInt32(), p.TryGetProperty("inTime", out var timed) && timed.ValueKind == JsonValueKind.Number ? timed.GetDouble() : null)
                    { Trouble = TroubleOf(p), Seconds = Number(p, "seconds") })]
                : [];
            var session = measures.TryGetProperty("session", out var of) && of.ValueKind == JsonValueKind.Number ? of.GetInt64() : (long?)null;
            var play = measures.TryGetProperty("play", out var through) && through.ValueKind == JsonValueKind.True;
            var day = DateOnly.Parse(r.Day, CultureInfo.InvariantCulture);
            // Kept since 15 November: how long it took (Wait for me kept its seconds before that), In time how it lay against the
            // click, and how what the music marks was played.
            var timing = inTime && measures.TryGetProperty("timing", out var lay) && lay.ValueKind == JsonValueKind.Array && lay.GetArrayLength() >= 2 ? new RunTiming(lay[0].GetDouble(), lay[1].GetDouble()) : null;
            List<MarkPlayed> marked = measures.TryGetProperty("marked", out var asked) && asked.ValueKind == JsonValueKind.Array
                ? [.. asked.EnumerateArray().Select(m => new MarkPlayed((Marking)m[0].GetInt32(), m[1].GetInt32(), m[2].GetInt32(), m[3].GetInt32(), m[4].GetInt32(), m[5].ValueKind == JsonValueKind.String ? m[5].GetString() : null))]
                : [];
            // Kept since 28 November: the key it was played in, when not the one it's written in.
            var transposed = measures.TryGetProperty("transposed", out var moved) && moved.ValueKind == JsonValueKind.Array && moved.GetArrayLength() == 2
                ? new Prima.Core.Music.Transposition(moved[0].GetInt32(), moved[1].GetInt32()) : default;
            var run = new PieceRun(DateTimeOffset.Parse(r.At, CultureInfo.InvariantCulture), day, inTime, r.Tempo, hands, from, stopped, bar, right, notes, share)
            {
                Id = r.Id, Session = session, Play = play, Trouble = TroubleOf(measures), To = to, Passes = passes,
                ScoreRevision = measures.TryGetProperty("scoreRevision", out var scoreRevision) ? scoreRevision.GetString() : null,
                ActivityTitle = measures.TryGetProperty("activityTitle", out var title) ? title.GetString() : r.Kind == "routine-generated" ? "Routine activity" : null,
                ExerciseObservation = measures.TryGetProperty("exerciseObservation", out var goal) ? goal.GetString() : null,
                Seconds = Number(measures, "took") ?? (inTime ? null : Number(measures, "seconds")), Timing = timing, Marked = marked,
                Transposed = transposed, KeyName = measures.TryGetProperty("key", out var key) && key.ValueKind == JsonValueKind.String ? key.GetString() : null,
                // Kept since 28 November: a loop counted to its clean times round in a row (Lock in, Practice it), and how it ended.
                Lock = measures.TryGetProperty("lockIn", out var locked) && locked.ValueKind == JsonValueKind.Object && locked.TryGetProperty("needed", out var needed)
                    ? new RunLock(needed.GetInt32(), locked.TryGetProperty("ended", out var ended) ? ended.GetString() ?? "stopped" : "stopped") : null,
            };
            return (r.SetId, run);
        }).ToList();
    });

    // What went wrong in each bar of a run or a pass, as it was kept: [bar, wrong, missed, off the beat, let go early, slips put
    // right, chord notes not together, those off the beat that were ahead of it] for each (slips and chords kept since 13
    // November, ahead since the 15th).
    private static List<BarTrouble> TroubleOf(JsonElement kept) => kept.TryGetProperty("trouble", out var bars) && bars.ValueKind == JsonValueKind.Array
        ? [.. bars.EnumerateArray().Select(b => new BarTrouble(b[0].GetInt32(), b[1].GetInt32(), b[2].GetInt32(), b[3].GetInt32(), b[4].GetInt32(),
            b.GetArrayLength() > 5 ? b[5].GetInt32() : 0, b.GetArrayLength() > 6 ? b[6].GetInt32() : 0, b.GetArrayLength() > 7 ? b[7].GetInt32() : 0))]
        : [];

    private static double? Number(JsonElement kept, string name) => kept.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    /// <summary>The marks a run left on the music, as it kept them, for each run of those asked for that kept them.</summary>
    public Task<Dictionary<long, string>> GetRunMarksAsync(IReadOnlyCollection<long> runs) => RunAsync(async c =>
    {
        var rows = await c.QueryAsync<(long Id, string Measures)>("SELECT Id, Measures FROM Attempt WHERE Id IN @runs", new { runs });
        var marks = new Dictionary<long, string>();
        foreach (var (id, measures) in rows)
        {
            using var kept = JsonDocument.Parse(measures);
            if (kept.RootElement.TryGetProperty("marks", out var left)) marks[id] = left.GetRawText();
        }
        return marks;
    });

    /// <summary>Starts a practice session on a piece: its id.</summary>
    public Task<long> StartSessionAsync(string piece, string way, DateTimeOffset at) => RunAsync(c => c.ExecuteScalarAsync<long>(
        "INSERT INTO PracticeSession (Piece, Started, LastPlayed, Way) VALUES (@piece, @at, @at, @way); SELECT last_insert_rowid();", new { piece, at = Iso(at), way }));

    /// <summary>
    /// Keeps a session's clock as it stands, and whether and when it finished. A finished session stays as it was finished: only
    /// carrying it on (<paramref name="reopen"/>) opens it again, so a save that comes late (a clock's tick as it finishes) can't.
    /// One saved as finished is practice done (<see cref="Practiced"/>).
    /// </summary>
    public async Task SaveSessionAsync(PracticeSession s, bool reopen = false)
    {
        var saved = await RunAsync(c => c.ExecuteAsync(
            "UPDATE PracticeSession SET Playing = @playing, Idle = @idle, Paused = @paused, LastPlayed = @lastPlayed, Way = @Way, Finished = @finished WHERE Id = @Id AND (Finished IS NULL OR @reopen)",
            new { s.Id, playing = s.Playing.TotalSeconds, idle = s.Idle.TotalSeconds, paused = s.Paused ? 1 : 0, lastPlayed = Iso(s.LastPlayed), s.Way, finished = s.Finished is { } at ? Iso(at) : null, reopen }));
        if (saved > 0 && s.Finished is not null) Practiced?.Invoke();
    }

    /// <summary>
    /// Raised once practice is saved as done: a piece's session finished, or a routine's activity. Prima takes a copy then, when the
    /// last is a day old (Storage/PrimaSync).
    /// </summary>
    public event Action? Practiced;

    /// <summary>A piece's sessions, oldest first.</summary>
    public Task<List<PracticeSession>> GetSessionsAsync(string? piece = null) => RunAsync(async c =>
        (await c.QueryAsync<(long Id, string Piece, string Started, double Playing, double Idle, long Paused, string LastPlayed, string Way, string? Finished)>(
            "SELECT Id, Piece, Started, Playing, Idle, Paused, LastPlayed, Way, Finished FROM PracticeSession WHERE @piece IS NULL OR Piece = @piece ORDER BY Started, Id", new { piece }))
        .Select(r => new PracticeSession(r.Id, r.Piece, DateTimeOffset.Parse(r.Started, CultureInfo.InvariantCulture), TimeSpan.FromSeconds(r.Playing), TimeSpan.FromSeconds(r.Idle), r.Paused == 1,
            DateTimeOffset.Parse(r.LastPlayed, CultureInfo.InvariantCulture), r.Way, r.Finished is null ? null : DateTimeOffset.Parse(r.Finished, CultureInfo.InvariantCulture))).ToList());

    /// <summary>
    /// What's been done: the attempts of one kind counted for each thing played (each exercise), and those of the other kinds
    /// given each counted whole (a drill, whichever scale was played in it).
    /// </summary>
    public Task<List<DoneRecord>> GetDoneAsync(string each, params string[] whole) => RunAsync(async c =>
        (await c.QueryAsync<(string Kind, string? SetId, long Times, long Days, string Last, double? CleanTempo)>(
            """
            SELECT Kind, CASE WHEN Kind = @each THEN SetId END AS Played, COUNT(*), COUNT(DISTINCT Day), MAX(Day),
                   MAX(CASE WHEN Clean = 1 AND Variant = 'in time'
                            AND COALESCE(CASE WHEN json_valid(Measures) THEN json_extract(Measures, '$.stopped') END, 0) = 0
                            AND COALESCE(CASE WHEN json_valid(Measures) THEN json_extract(Measures, '$.complete') END, 1) = 1
                            THEN Tempo END)
            FROM Attempt WHERE Kind = @each OR Kind IN @whole GROUP BY Kind, Played
            """, new { each, whole }))
        .Select(r => new DoneRecord(r.Kind, r.SetId, (int)r.Times, (int)r.Days, DateOnly.Parse(r.Last, CultureInfo.InvariantCulture), r.CleanTempo)).ToList());

    public Task<List<DayRecord>> GetDaysAsync(DateOnly since) => RunAsync(async c => (await c.QueryAsync<(string Day, double Minutes, string? Plan, string StepsDone, long ShortDone)>("SELECT Day, Minutes, Plan, StepsDone, ShortDone FROM PracticeDay WHERE Day >= @since ORDER BY Day", new { since = Iso(since) }))
        .Select(r => new DayRecord(DateOnly.Parse(r.Day, CultureInfo.InvariantCulture), r.Minutes, r.Plan, r.StepsDone, r.ShortDone == 1)).ToList());

    /// <summary>Adds practice time to a day.</summary>
    public Task AddMinutesAsync(DateOnly day, double minutes) => RunAsync(c => c.ExecuteAsync(
        "INSERT INTO PracticeDay (Day, Minutes) VALUES (@day, @minutes) ON CONFLICT (Day) DO UPDATE SET Minutes = Minutes + excluded.Minutes", new { day = Iso(day), minutes }));

    /// <summary>Keeps the day's plan, made once a day.</summary>
    public Task SavePlanAsync(DateOnly day, string plan) => RunAsync(c => c.ExecuteAsync(
        "INSERT INTO PracticeDay (Day, Plan) VALUES (@day, @plan) ON CONFLICT (Day) DO UPDATE SET Plan = excluded.Plan", new { day = Iso(day), plan }));

    /// <summary>Marks a step of the day's plan done, and the five-minute plan when both its steps are.</summary>
    public Task MarkStepAsync(DateOnly day, StepKind step, bool shortPlanDone = false, int? timedPassages = null) => RunAsync(async c =>
    {
        var done = shortPlanDone;
        var stepName = step + ";";
        if (!done && step is StepKind.Notes or StepKind.SightReading)
        {
            var saved = await c.QuerySingleOrDefaultAsync<(string? Plan, string? StepsDone)>("SELECT Plan, StepsDone FROM PracticeDay WHERE Day = @day", new { day = Iso(day) });
            var shortPlan = saved.Plan is not null && JsonSerializer.Deserialize<DayPlan>(saved.Plan, Json)?.Short == true;
            if (step == StepKind.SightReading && timedPassages < (shortPlan ? 2 : 4)) return;
            if (shortPlan)
            {
                var notesDone = step == StepKind.Notes || saved.StepsDone?.Contains(StepKind.Notes + ";") == true;
                var count = timedPassages ?? await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Attempt WHERE Day = @day AND Kind = 'passage'", new { day = Iso(day) });
                done = notesDone && count >= 2;
                // Two passages finish this version, but switching back to the full plan still needs four.
                if (step == StepKind.SightReading && count < 4) stepName = "";
            }
        }
        await c.ExecuteAsync(
            "INSERT INTO PracticeDay (Day, StepsDone, ShortDone) VALUES (@day, @step, @done) ON CONFLICT (Day) DO UPDATE SET StepsDone = CASE WHEN instr(StepsDone, @step) > 0 THEN StepsDone ELSE StepsDone || @step END, ShortDone = MAX(ShortDone, excluded.ShortDone)",
            new { day = Iso(day), step = stepName, done = done ? 1 : 0 });
    });

    /// <summary>
    /// Start over: everything Prima keeps about the playing goes, as one piece of work, so it's as on its first open, with the
    /// settings and the Library as they are. Levels and tracks (the drills', the exercises' and those kept in My routine), note cards
    /// and answers, every run (and with them what's next on each piece and the marks runs left on its music), practice days and
    /// sessions, routines and requests, which sight-reading passages have come up, and on each piece where it was left, the tempo
    /// set for it, the hand practiced (Piece.razor's Library.Hands.{id}) and when it was last opened. The Library's pieces stay,
    /// with their files, readings and excerpts, and so do the choices of how a piece shows (its view) and how each screen plays
    /// (In time or Wait for me).
    /// </summary>
    public Task StartOverAsync() => RunAsync(async c =>
    {
        await using var transaction = (SqliteTransaction)await c.BeginTransactionAsync();
        await c.ExecuteAsync("""
            DELETE FROM RoutineAttempt; DELETE FROM RoutineExecution; DELETE FROM RoutineDay; DELETE FROM RoutineDefinition; DELETE FROM RoutineGeneration;
            DELETE FROM Setting WHERE Key = 'Routine.ActiveRevision' OR Key LIKE 'Library.Hands.%';
            DELETE FROM Track; DELETE FROM NoteCard; DELETE FROM NoteAnswer; DELETE FROM Attempt; DELETE FROM PracticeDay; DELETE FROM PracticeSession;
            UPDATE Excerpt SET Used = 0, LastUsed = NULL;
            UPDATE Piece SET Position = NULL, Tempo = NULL, Opened = NULL;
            """, transaction: transaction);
        await transaction.CommitAsync();
    });

    /// <summary>The database file, for backing up.</summary>
    public string DatabasePath => databasePath;

    /// <summary>Waits for every piece of work started so far, so the file is complete (before a backup).</summary>
    public Task FlushAsync() => RunAsync(_ => Task.CompletedTask);

    /// <summary>
    /// Runs <paramref name="work"/> with nothing of Prima's holding the data file open, so a restore can put a copy's in its place
    /// (the Kit's sync does, Storage/PrimaSync): its own place on the lane, after everything before it and before anything after,
    /// with the pooled connections closed. What comes after opens the file afresh.
    /// </summary>
    public async Task WhileClosedAsync(Func<Task> work)
    {
        Task closed;
        lock (laneGate)
        {
            closed = lane.ContinueWith(async _ =>
            {
                SqliteConnection.ClearAllPools();
                try
                {
                    await work();
                }
                finally
                {
                    schemaReady = false;
                }
            }, CancellationToken.None, TaskContinuationOptions.DenyChildAttach, TaskScheduler.Default).Unwrap();
            lane = closed;
        }
        await closed;
    }
}
