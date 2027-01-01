// Preview host: Prima's real screens (Prima.UI) in a browser, as Blazor Server, against sample data in a SQLite file, so a cloud
// session can render and screenshot them (see CLAUDE.md). /seed/{scenario} sets up the data, and /keys/... plays a simulated piano.
using System.Globalization;
using Microsoft.Data.Sqlite;
using Playground.AI.Assist;
using Playground.Sync;
using Playground.Updates;
using System.Text.Json;
using Prima.Core.Generation;
using Prima.Core.Keyboard;
using Prima.Core.Music;
using Prima.Core.Practice;
using Prima.Core.Routines;
using Prima.Core.Transcription;
using Prima.Preview;
using Prima.Preview.Components;
using Prima.UI;
using Prima.UI.Host;
using Prima.UI.Practice;
using Prima.UI.Routines;
using Prima.UI.Storage;
using Prima.UI.Transcription;

var dbPath = Path.Combine(AppContext.BaseDirectory, "preview.db");
var builder = WebApplication.CreateBuilder(args);
// The MEI the browser makes from a MusicXML file comes back over SignalR, and a piece's is far bigger than its 32 KB default.
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddHubOptions(o => o.MaximumReceiveMessageSize = 16 * 1024 * 1024);
builder.Services.AddSingleton<IClock, StopwatchClock>();
// The stand-in piano, played from the /keys routes; the same one a build from the PC puts in front of the tablet's.
builder.Services.AddSingleton(sp => new StandInKeyboard(sp.GetRequiredService<IClock>()));
builder.Services.AddSingleton<IKeyboard>(sp => sp.GetRequiredService<StandInKeyboard>());
builder.Services.AddSingleton<StandInPlayer>();
// The Library's music (Music/library), and a file picker /files/next fills (?path=…, repeated for several files).
var root = new DirectoryInfo(AppContext.BaseDirectory);
while (root is not null && !File.Exists(Path.Combine(root.FullName, "Directory.Build.props"))) root = root.Parent;
builder.Services.AddSingleton<ILibraryBundle>(new FolderBundle(Path.Combine(root?.FullName ?? ".", "Music", "library")));
builder.Services.AddSingleton<PreviewFiles>();
builder.Services.AddSingleton<IFiles>(sp => sp.GetRequiredService<PreviewFiles>());
builder.Services.AddSingleton<ISystemBars, NoSystemBars>();
builder.Services.AddSingleton<PreviewSpeaker>();
builder.Services.AddSingleton<ISpeaker>(sp => sp.GetRequiredService<PreviewSpeaker>());
// Claude answers from saved replies (PreviewClaude), never the API; the key is kept in memory (AddPrima's default).
builder.Services.AddSingleton<PreviewClaude>();
builder.Services.AddSingleton<IClaude>(sp => sp.GetRequiredService<PreviewClaude>());
// Copies of the data (Kit/Playground.Sync, Storage/PrimaSync): in "copies" beside the preview's data, a folder for this install as
// the tablet keeps them in Documents/Prima backups, and the folder picker finds every install's in it. A clock that can be set back,
// for a copy days old; no wait as the preview starts. /copies/{scenario} sets one up.
var copies = Path.Combine(AppContext.BaseDirectory, "copies");
var clock = new PreviewClock();
builder.Services.AddSingleton(clock);
builder.Services.AddSingleton<TimeProvider>(clock);
builder.Services.AddSingleton(new PreviewStore(new FolderStore(Path.Combine(copies, "Installed 2026-10-01 090000"), $"Documents/{PrimaSync.Folder}")));
builder.Services.AddSingleton<ISyncStore>(sp => sp.GetRequiredService<PreviewStore>());
builder.Services.AddSingleton(new PreviewPicker(copies));
builder.Services.AddSingleton<ISyncPicker>(sp => sp.GetRequiredService<PreviewPicker>());
builder.Services.AddSingleton(sp => PrimaSync.Options(sp, dbPath) with { StartDelay = TimeSpan.Zero });
builder.Services.AddPrima(dbPath);
// Updates: GitHub and the tablet stood in for (Kit/Playground.Updates); /updates/{scenario} sets what's installed and what's out.
builder.Services.AddStandInUpdates(new UpdateOptions("prima", "prima.apk"), "Prima");

var app = builder.Build();
// An address no page has shows the app's own not-found page, as the tablet's router does.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AddAdditionalAssemblies(typeof(Routes).Assembly);

// Clears the data, then fills it for a scenario (in Seeds, below): "empty" is the first run, "fresh" just after the welcome,
// "today" six weeks in with today half done, "summary" today finished, "months" three months in.
async Task Clear(PrimaStore store, PrimaSettings settings, PreviewClaude claude)
{
    claude.Reset();
    await store.GetSettingsAsync(); // ensures the schema exists
    using (var connection = new SqliteConnection($"Data Source={dbPath}"))
    {
        connection.Open();
        foreach (var table in new[] { "Setting", "Track", "NoteCard", "NoteAnswer", "Attempt", "PracticeDay", "PracticeSession", "ClaudeCall", "PieceReading", "PieceMarks" }) new SqliteCommand($"DELETE FROM {table}", connection).ExecuteNonQuery();
        // No PDF read into notes: their excerpts and grades go, and the bundle's levels come back when the Library next opens.
        new SqliteCommand("DELETE FROM Excerpt WHERE Piece IN (SELECT Id FROM Piece WHERE Format = 'pdf'); UPDATE Piece SET Mei = NULL, Reasons = NULL WHERE Format = 'pdf'", connection).ExecuteNonQuery();
    }
    await store.LoadAsync(settings);
}

app.MapGet("/seed/{scenario}", async (string scenario, PrimaStore store, PrimaSettings settings, PreviewClaude claude) =>
{
    await Clear(store, settings, claude);
    await Seeds.Fill(scenario, store, settings);
    return Results.Text(scenario);
});

// A practice session on the Minuet in G to look back on (PracticeSeeds): "general", "learning", "phrasing" or "mastering", each
// with the days before behind it, or "first", the first sitting on the piece; today's of 20, 40 or 60 minutes, left going, so
// the piece (library/pdmx-QmUq8P8pvoDes682mBCKFiSSdvmfdAXak31oEPnxVNBAqv) opens under its cover, with Finish practice on it.
// Open the Library once first: the piece has to be stored.
app.MapGet("/seed/practice/{who}/{minutes:int}", async (string who, int minutes, PrimaStore store, PrimaSettings settings, PreviewClaude claude) =>
{
    if (!PracticeSeeds.Players.Contains(who)) return Results.Text(string.Join(", ", PracticeSeeds.Players));

    await Clear(store, settings, claude);
    await Seeds.Fill("fresh", store, settings);
    return Results.Text(await PracticeSeeds.Fill(who, minutes, store, settings));
});

// A routine of its activities, comma-separated (a drill's key, or "exercise:" and an exercise's id, in Wait for me), accepted as if
// planned (the stand-in Claude can't plan one), its first begun today with "spent" seconds on it (60 unless said), so its bar asks
// how it felt: that first activity's address in the routine, to open it as from the routine's page.
app.MapGet("/seed/routine/{activities}", async (string activities, int? spent, PrimaStore store, RoutineService routines) =>
{
    RoutineItem[] items = [.. activities.Split(',').Select(a => a.StartsWith("exercise:")
        ? new RoutineItem { Id = a[9..], TargetId = a[9..], Title = Exercises.Find(a[9..])?.Name ?? a, Purpose = "Warm up", Minutes = 2, Hands = HandUse.Right, Mode = "wait" }
        : new RoutineItem { Id = a, Kind = "drill", TargetId = a, Title = DrillCatalog.Find(a)?.Name ?? a, Purpose = "Warm up", Minutes = 2, Hands = HandUse.Together })];
    var (request, draft) = (new RoutineRequest(10, "Reading"), new RoutineDraft("Reading", "A reading warm-up", items));
    var (id, now, prepared) = (Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, RoutineCompiler.Prepare(draft, request));
    var job = new RoutineGenerationJob(id, 0, RoutineGenerationState.Ready, now, request, new(now, []), null, "preview", "preview", draft, prepared);
    await store.CreateRoutineJobAsync(job);
    await store.AcceptRoutineAsync(job.Id);
    var day = await store.GetOrCreateRoutineDayAsync(DateOnly.FromDateTime(DateTime.Now));
    var address = await routines.OpenAsync(day!.Id, items[0].Id);
    await store.CheckpointRoutineExecutionAsync(address[(address.IndexOf("execution=") + 10)..], spent ?? 60);
    return Results.Text(address);
});

// Routines (the Routines screen): two of Claude's kept, one practiced yesterday and the other followed with an activity done
// today; a request ready to look over; one that didn't finish; and four of your own, played over the last four weeks (the
// scales getting faster, the reading all done today, the jumps a week ago, the thirds not yet), the scales, the reading and
// Claude's leaps starred. Any routines before are cleared first.
app.MapGet("/seed/routines", async (PrimaStore store, RoutineService routines) =>
{
    using (var connection = new SqliteConnection($"Data Source={dbPath}"))
    {
        connection.Open();
        foreach (var table in new[] { "RoutineAttempt", "RoutineExecution", "RoutineDay", "RoutineDefinition", "RoutineGeneration" }) new SqliteCommand($"DELETE FROM {table}", connection).ExecuteNonQuery();
        new SqliteCommand("DELETE FROM Setting WHERE Key = 'Routine.ActiveRevision'", connection).ExecuteNonQuery();
    }
    await store.SaveTrackAsync<List<string>>("routine-stars", []);
    var (now, today) = (DateTimeOffset.UtcNow, DateOnly.FromDateTime(DateTime.Now));
    // A drill's catalogue entry (its id the drill's, "geography") is a drill, not an exercise.
    RoutineItem Item(string id, int minutes) => Exercises.Find(id) is { Kind: not ExerciseKind.Drill } exercise
        ? new RoutineItem { Id = id, TargetId = id, Title = exercise.Name, Purpose = "Land it the first time", Minutes = minutes, Hands = HandUse.Right, Mode = "wait" }
        : new RoutineItem { Id = id, Kind = "drill", TargetId = id, Title = DrillCatalog.Find(id)?.Name ?? id, Purpose = "Warm up", Minutes = minutes, Hands = HandUse.Together };
    async Task<RoutineGenerationJob> Job(string title, string summary, string goal, RoutineGenerationState state, params RoutineItem[] items)
    {
        var request = new RoutineRequest(Math.Max(5, items.Sum(i => i.Minutes)), goal);
        var draft = items.Length > 0 ? new RoutineDraft(title, summary, items) : null;
        var job = new RoutineGenerationJob(Guid.NewGuid().ToString("N"), 0, state, now, request, new(now, []), null, "preview", "preview", draft,
            draft is null ? null : RoutineCompiler.Prepare(draft, request), state == RoutineGenerationState.Failed ? "Claude couldn't be asked: the key was refused." : null);
        await store.CreateRoutineJobAsync(job);
        return job;
    }
    // Spelled as Claude once wrote it, before it was asked for American spelling: Prima shows it as practice.
    var landing = await Job("Landing on A", "Find your way around the keys, warm up some leaps, then practise the two leaps up to A.", "The jump to A",
        RoutineGenerationState.Ready, Item("geography", 4), Item("octave-jump", 5), Item("jump-ladder", 5));
    await store.AcceptRoutineAsync(landing.Id);
    var yesterday = (await store.GetOrCreateRoutineDayAsync(today.AddDays(-1)))!;
    await store.CheckpointRoutineExecutionAsync((await store.BeginRoutineExecutionAsync(yesterday.Id, "geography")).Id, 240);
    var reading = await Job("Reading, a little faster", "Notes on both staves, then intervals, at the edge of what reads easily.", "Reading speed",
        RoutineGenerationState.Ready, Item("notes", 4), Item("intervals", 4), Item("octave-jump", 3));
    await store.AcceptRoutineAsync(reading.Id);
    var day = (await store.GetOrCreateRoutineDayAsync(today))!;
    // Played for four minutes, then done: "last practiced" needs time played.
    var done = await store.BeginRoutineExecutionAsync(day.Id, "notes");
    await store.CheckpointRoutineExecutionAsync(done.Id, 240);
    await store.CompleteRoutineExecutionAsync(done.Id);
    await Job("Left-hand chords", "Chord shapes for the waltz's left hand, then the bars they're in.", "Left-hand chords in the waltz",
        RoutineGenerationState.Ready, Item("jump-ladder", 4), Item("geography", 3));
    await Job("", "", "The jumps in the Aria", RoutineGenerationState.Failed);

    // Yours: each activity an exercise or a drill from the catalogue, for its minutes.
    PreparedRoutineItem Mine(string id, int minutes)
    {
        var activity = OwnRoutines.Activity(Exercises.Find(id) ?? Exercises.All.First(e => e.Route == $"drills/{id}"));
        return activity with { Recipe = activity.Recipe with { Minutes = minutes } };
    }
    // Each day played, every activity for its minutes, a run each: In time at a tempo moving from one to the other over the days
    // (none for a drill to read), clean but every third.
    async Task Played(RoutineDefinition routine, int[] daysAgo, Dictionary<string, (double From, double To)> tempos)
    {
        var days = daysAgo.OrderByDescending(d => d).ToList();
        foreach (var (ago, n) in days.Select((d, i) => (d, i)))
        {
            var on = today.AddDays(-ago);
            var day = (await store.GetOrCreateRoutineDayAsync(on, routine.Revision))!;
            foreach (var (prepared, k) in routine.Items.Select((p, k) => (p, k)))
            {
                var item = prepared.Recipe;
                double? tempo = tempos.TryGetValue(item.TargetId, out var t) ? Math.Round(t.From + (t.To - t.From) * n / Math.Max(1, days.Count - 1)) : null;
                var execution = await store.BeginRoutineExecutionAsync(day.Id, item.Id);
                var at = new DateTimeOffset(on.ToDateTime(new TimeOnly(18, 0)), TimeSpan.Zero).AddMinutes(k);
                var attempt = new AttemptRecord(0, at, on, item.Kind == "drill" ? item.TargetId : "exercise", tempo is null ? null : "in time", item.TargetId, null, tempo, null, "{}", "[]", null, "{}", 1, (n + k) % 3 != 1, null);
                await store.RecordRoutineAttemptAsync(execution.Id, Guid.NewGuid().ToString("N"), attempt, item.Minutes * 60, 1);
            }
        }
    }
    foreach (var (id, tempo) in new[] { ("chromatic", 76.0), ("scale-parting", 72.0), ("trill-2-3", 60.0), ("trill-bursts", 66.0), ("thumb-three", 69.0), ("octave-jump", 66.0), ("jump-ladder", 60.0), ("chord-jump", 50.0) })
    {
        var exercise = Exercises.Find(id)!;
        await store.SaveTrackAsync($"exercise:{id}", new ExerciseChoice(0, false, exercise.Hands[0], tempo));
    }
    var scales = await routines.MakeAsync("Scales and trills", [Mine("scales", 3), Mine("chromatic", 2), Mine("scale-parting", 4), Mine("trill-2-3", 2), Mine("trill-bursts", 3), Mine("thumb-three", 2)]);
    await Played(scales, [1, 2, 4, 5, 8, 9, 11, 13, 14, 16, 18, 21, 23, 26], new() { ["chromatic"] = (66, 76), ["scale-parting"] = (72, 72), ["trill-2-3"] = (60, 60), ["trill-bursts"] = (54, 66), ["thumb-three"] = (60, 69) });
    var readingWarmUp = await routines.MakeAsync("Reading warm-up", [Mine("notes", 3), Mine("intervals", 3), Mine("keys", 2), Mine("rhythm", 2)]);
    await Played(readingWarmUp, [0, 1, 2, 3, 4, 6, 7, 8, 10, 11, 12, 13, 15, 16, 17, 18, 19, 20, 22, 24, 25, 27], []);
    var jumps = await routines.MakeAsync("Jumps, slow then faster", [Mine("octave-jump", 4), Mine("jump-ladder", 4), Mine("chord-jump", 4)]);
    await Played(jumps, [6, 9, 12], new() { ["octave-jump"] = (60, 66), ["jump-ladder"] = (56, 60), ["chord-jump"] = (50, 50) });
    await routines.MakeAsync("Thirds and bounces", [Mine("thirds", 3), Mine("bounce", 3), Mine("two-to-one", 2)]);
    foreach (var starred in new[] { scales.Revision, readingWarmUp.Revision, (await store.GetRoutineJobAsync(landing.Id))!.AcceptedRevision! }) await routines.StarAsync(starred, true);
    return Results.Text("routines");
});

// Routines as on a fresh install: none but the ones that come with Prima, put in as they are when Prima first starts.
app.MapGet("/seed/standard-routines", async (PrimaStore store) =>
{
    using (var connection = new SqliteConnection($"Data Source={dbPath}"))
    {
        connection.Open();
        foreach (var table in new[] { "RoutineAttempt", "RoutineExecution", "RoutineDay", "RoutineDefinition", "RoutineGeneration" }) new SqliteCommand($"DELETE FROM {table}", connection).ExecuteNonQuery();
        new SqliteCommand("DELETE FROM Setting WHERE Key = 'Routine.ActiveRevision'", connection).ExecuteNonQuery();
    }
    await store.SaveTrackAsync<List<string>>("routine-stars", []);
    await store.SaveTrackAsync<List<string>>(RoutineService.StandardTrack, []);
    await RoutineService.PutInStandardAsync(store);
    return Results.Text($"{BuiltInRoutines.All.Count} routines that come with Prima");
});

// The stand-in piano: plugged in or out, keys and pedals, Active Sensing, and taps on the click's beats for the timing calibration.
// The click as the tablet's is until its audio's timestamp comes: for `ms` after it starts its beats are guessed `delay` ms early.
app.MapGet("/click/settling", (int ms, int delay, IClick click) =>
{
    if (click is not GridClick grid) return Results.Text("not the preview's click");
    (grid.Settling, grid.Delay) = (TimeSpan.FromMilliseconds(ms), TimeSpan.FromMilliseconds(delay));
    return Results.Text($"guessed {delay} ms early for {ms} ms after it starts");
});
app.MapGet("/keys/connect", (StandInKeyboard keys) => { keys.Plug(true); return Results.Text("connected"); });
app.MapGet("/keys/disconnect", (StandInKeyboard keys) => { keys.Plug(false); return Results.Text("disconnected"); });
// Two voices layered on the keys, as the P-225's Dual: each key and pedal then says its message on channels 1 and 2.
app.MapGet("/keys/dual", (bool on, StandInKeyboard keys) => { keys.Voices = on ? 2 : 1; return Results.Text(on ? "two voices on each key" : "one voice"); });
app.MapGet("/keys/play", (string notes, int? velocity, int? hold, StandInKeyboard keys) =>
{
    keys.Play(notes.Split(',').Select(n => int.Parse(n, CultureInfo.InvariantCulture)), velocity ?? 80, hold ?? 300);
    return Results.Text($"played {notes}");
});
app.MapGet("/keys/pedal", (int controller, int value, StandInKeyboard keys) => { keys.Pedal(controller, value); return Results.Text("pedal"); });
app.MapGet("/keys/sense", (int? seconds, double? jitter, StandInKeyboard keys) => { keys.Sense(seconds ?? 70, jitter ?? 1.2); return Results.Text("sensed"); });
app.MapGet("/keys/tap-beats", (int from, int count, double? offset, double? spread, Click click, StandInKeyboard keys) =>
{
    var random = new Random(5);
    for (var beat = from; beat < from + count; beat++)
    {
        var at = click.BeatTime(beat) + (long)((offset ?? -20) * 1e6 + (random.NextDouble() - 0.5) * 2 * (spread ?? 15) * 1e6);
        keys.PlayAt(NoteName.MiddleC, 70, at, at + 150_000_000);
    }
    return Results.Text($"tapped {count} beats");
});
// Plays the run in progress: a share of notes right (the rest a key away), a lean and a spread in ms, and optionally nothing from
// a bar on (a stop), a share of notes with a slip (the key above, just before the right one), a share let go at 60% of their
// length, every chord rolled ("roll", the ms between its keys), a drift ("drift", ms a beat: -10 speeds up, 10 slows down), and
// each key held a share of its note ("hold": 1.1 runs into the next, 0.5 is detached). In one go, ending the run, so a summary
// can be screenshotted without waiting; or with "live", each note when it's due, as from the piano, so the sheet marks them
// during the run. "hard" plays some stretches worse, as a person stumbles in a few bars: their beats from the run's first
// ("108-114;156-162"), with "hardRight" the share right there (0.4 unless said), and "hardLean" and "hardSpread" their timing
// (the run's own unless said: hardLean=-70 rushes them, hardSpread=60 makes them uneven).
app.MapGet("/keys/perform", (double? right, double? lean, double? spread, int? stop, bool? live, double? slips, double? early, int? roll, double? drift, double? hold, string? hard, double? hardRight, double? hardLean, double? hardSpread, StandInPlayer player) =>
    Results.Text(player.Perform(new(right ?? 0.95, lean ?? -15, spread ?? 12, stop, live == true, slips, early, roll, drift, hold, hard, hardRight ?? 0.4, hardLean, hardSpread))));
// Answers the drill item on screen: right, or wrong. A step's keys go down together, or with "apart" one at a time, that many
// ms after the one before, as a chord played a note at a time.
app.MapGet("/keys/answer", async (bool? right, int? apart, StandInPlayer player) => Results.Text(await player.Answer(right ?? true, apart)));
// A piece's notes' names as What's this's choices compare them: which notes ("hard" the app's hard ones, "ledgers1", "ledgers2",
// "ledgers3" that many ledger lines or more, "signature" a key signature's sharp or flat, "all") and how each is said ("letters",
// "octaves", or the app's own, octaves only far off the staff), as [id, name] for the sheet's names().
app.MapGet("/names/{id}", async (string id, string? which, string? say, PrimaStore store) =>
{
    if (await store.GetMeiAsync(id) is not { } mei) return Results.NotFound();
    var notes = NoteNames.Of(MeiReader.Read(mei)).Where(n => !n.Doubled).Where(n => which switch
    {
        "all" => true,
        "ledgers1" => n.Ledgers >= 1,
        "ledgers2" => n.Ledgers >= 2,
        "ledgers3" => n.Ledgers >= 3,
        "signature" => n.Hard.HasFlag(Hard.Signature),
        _ => NoteNames.IsHard(n),
    });
    return Results.Json(notes.Select(n => new[] { n.Id, say switch { "letters" => n.Letter, "octaves" => $"{n.Letter}{n.Plays.Octave}", _ => NoteNames.Label(n) } }));
});
// The glossary's examples, each entry's id and the MEI of its example, for checking they engrave.
app.MapGet("/glossary/examples", () => Results.Json(Prima.UI.Glossary.GlossaryEntries.All.Select(e => new { e.Id, e.Marks, e.Example })));
// Every form of an exercise, for checking each one engraves: each key and choice of hands it offers and, for a family, each
// combination of its variations, with the MEI and how many note heads it should draw.
app.MapGet("/exercises/forms/{id}", (string id) =>
{
    if (Exercises.Find(id) is not { Music: not null } exercise) return Results.NotFound();

    var family = ExerciseFamilies.Of(exercise.Id);
    var forms = from variation in family?.Every().Select(v => (FamilyChoice?)v) ?? [null]
                from key in variation is null ? Exercises.KeysOf(exercise) : family!.KeysOf(exercise, variation)
                from hands in exercise.Hands
                let score = variation is null ? exercise.Music(key, hands) : family!.Music(key, hands, variation)
                select new { key = key.Name, key.Fifths, key.Minor, hands = hands.ToString(), variation = variation?.ToString(), heads = score.Bars.Sum(b => b.Voices.Sum(v => v.Events.OfType<Notes>().Sum(n => n.Tones.Count))), mei = MeiWriter.Write(score) };
    return Results.Json(forms);
});
// An exercise as it was last played, so its page opens that way: /seed/exercise/bounce?fifths=2&hands=Together&variation=interval=third;quick=4
app.MapGet("/seed/exercise/{id}", async (string id, int? fifths, bool? minor, HandUse? hands, double? tempo, string? variation, PrimaStore store) =>
{
    if (Exercises.Find(id) is not { } exercise) return Results.NotFound();

    await store.SaveTrackAsync($"exercise:{id}", new ExerciseChoice(fifths ?? 0, minor ?? false, hands ?? exercise.Hands[0], tempo ?? exercise.Tempo) { Variation = variation });
    return Results.Text($"{id}: {new Key(fifths ?? 0, minor ?? false).Name}, {hands ?? exercise.Hands[0]}, {variation}");
});
app.MapGet("/keys/sent", (StandInKeyboard keys) => Results.Text(string.Join('\n', keys.Sent.Select(s => $"{s.AtNs} {Convert.ToHexString(s.Message)}"))));
// What the tablet's speaker was given to play (a piece's opening without the piano), and how often it was stopped.
app.MapGet("/speaker/played", (PreviewSpeaker speaker) => Results.Text($"stopped {speaker.Stops} times\n{string.Join('\n', speaker.Played.Select(p => $"{p.At:HH:mm:ss} {p.Bytes} bytes"))}"));
// The next file "picked" for an import: a file on this machine, by path.
// The stand-in Claude: a key on the tablet or not (one ending a1B2, as in the mock-ups), a key file for Settings to find, how it
// answers (?delay=ms, ?fail=OutOfCredit&after=2), and three pieces read this month for Settings' ledger.
app.MapGet("/claude/key", async (bool? clear, IAssistKeyStore keys) =>
{
    if (clear == true) await keys.RemoveAsync();
    else await keys.SetAsync("sk-ant-api03-preview-only-not-a-real-key-a1B2");
    return Results.Text(clear == true ? "no key" : "key set");
});
app.MapGet("/claude/file", async (string? text, ClaudeKeyFile file) =>
{
    await File.WriteAllTextAsync(file.Path, text ?? "sk-ant-api03-preview-only-not-a-real-key-c3D4");
    return Results.Text(file.Path);
});
app.MapGet("/claude/script", (int? delay, string? fail, int? after, PreviewClaude claude) =>
{
    claude.Reset();
    if (delay is { } ms) claude.DelayMs = ms;
    if (fail is not null) (claude.Fail, claude.FailAfter) = (Enum.Parse<AnswerKind>(fail, ignoreCase: true), after ?? 0);
    return Results.Text($"delay {claude.DelayMs} ms, failing with {claude.Fail?.ToString() ?? "nothing"} after {claude.FailAfter}");
});
app.MapGet("/claude/spend", async (PrimaStore store) =>
{
    var pieces = await store.GetPiecesAsync();
    var today = DateTimeOffset.Now;
    foreach (var (number, cost, daysAgo) in new[] { ("No. 13", 0.74m, 0), ("No. 17", 0.81m, 2), ("No. 8", 0.62m, 6) })
    {
        if (pieces.FirstOrDefault(p => p.IsPdf && p.Title.EndsWith(number, StringComparison.Ordinal)) is not { } piece) continue;
        await store.AddClaudeCallAsync(new AssistCall(today.AddDays(-Math.Min(daysAgo, today.Day - 1)), "prima.read-system", 1, "preview", 1, AnswerKind.Answered,
            "Read.", "{}", "{}", 1, new Usage(0, 0, 0, 0, cost, TimeSpan.Zero), "preview", ""), piece.Id);
    }
    return Results.Text("spent");
});
// A reading waiting on a PDF to be looked over, as a conversion leaves one (the preview can't run a conversion): the saved
// systems, whatever the PDF. Open the piece and tap Convert PDF for its review, with Throw away… and Keep.
app.MapGet("/seed/reading/{id}", async (string id, PrimaStore store) =>
{
    if ((await store.GetPiecesAsync()).FirstOrDefault(p => p.Id == id) is not { IsPdf: true }) return Results.Text("no PDF with that id");
    var systems = PreviewClaude.SavedSystems;
    var draft = new ReadingDraft(true, "", ReadingScore.Mei(ReadingScore.Build(systems).Score), [], [.. systems.Select((_, i) => new SystemStatus(1, i + 1, SystemStep.Done, ""))],
        0.44m, TimeSpan.FromSeconds(48), [.. systems], 1, 1);
    await store.SaveReadingAsync(id, JsonSerializer.Serialize(draft, AssistSchema.Json));
    return Results.Text($"a reading of {systems.Count} systems waits on {id}");
});

// What Settings › Updates shows: "ready" (1.0.7 installed, 1.0.9 out), "pc" (a build from the PC), "current" (1.0.9, the newest),
// or "none" (no release yet). It checks again at once, as the Check button does.
app.MapGet("/updates/{scenario}", async (string scenario, StandInUpdates standIn, Updater updates) =>
{
    const string notes = """
        Changes since prima-1.0.7:

        - Prima: choose where to play on the music itself, with a strip of every bar and a thumb to drag
        - Prima: Read again takes what you see, trouble says what stopped it, and readings keep their marks
        - Prima: notes under an 8va line are expected where they sound, so playing them right marks them right
        - PDF to notation: reads fingering, slurs, dynamics, hairpins and pedal, and Read again takes a hint
        - Prima: Settings › Claude, and the key kept in the tablet's secure storage
        - Prima: a tap on a bar always takes, loops stretch by tapping, and About shows under the music
        - Prima: read a PDF's notes with Claude, check them against the print, and keep them as notation

        Built from e70ce42. Signed by the key with SHA-256 968f7e9ccea0277bb04bd467b9a2e87b7217a5a2e10bff76d5a0bff119cc7169.
        """;
    switch (scenario)
    {
        case "ready": standIn.Show("1.0.7", 9, notes); break;
        case "pc": standIn.Show("1.0", 9, notes); break;
        case "current": standIn.Show("1.0.9", 9, notes); break;
        case "none": standIn.Show("1.0", 0); break;
        default: return Results.Text("ready, pc, current or none");
    }
    await updates.CheckAsync(evenIfRecent: true);
    return Results.Text($"{updates.Status.Step}: {updates.Status.Message}");
});
// Copies of the data, for Settings › Your data: "none" (no copy yet), "fresh" (one just now), "old" (one three days old, which the
// next start replaces), "held" (an update to 1.0.12 whose first start found runs missing: the copy from before is kept), "other" (a
// copy an install before this one kept, which the folder picker finds), "busy" (a copy writing slowly, to see its progress; "fast"
// lets it finish). /copies/file?path= is the next file the picker picks.
app.MapGet("/copies/{scenario}", async (string scenario, Syncer sync, PreviewStore store, PreviewClock time) =>
{
    switch (scenario)
    {
        case "none":
            if (Directory.Exists(copies)) Directory.Delete(copies, recursive: true);
            break;
        case "fresh":
            await sync.CopyAsync();
            break;
        case "old":
            time.Offset = TimeSpan.FromDays(-3);
            try { await sync.CopyAsync(SyncReason.Scheduled); }
            finally { time.Offset = TimeSpan.Zero; }
            break;
        case "held":
            // Taken on 1.0.11 just before the update; the update's first start then finds half the runs gone.
            await sync.CopyAsync(SyncReason.BeforeUpdate, "Prima 1.0.12");
            var manifest = Directory.GetFiles(Path.Combine(store.Folder.Root, "copies"), "*.json").Order(StringComparer.Ordinal).Last();
            File.WriteAllText(manifest, File.ReadAllText(manifest).Replace($"\"version\": \"{sync.Options.Version}\"", "\"version\": \"1.0.11\""));
            using (var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False"))
            {
                connection.Open();
                new SqliteCommand("DELETE FROM Attempt WHERE Id % 2 = 0", connection).ExecuteNonQuery();
            }
            await sync.StartAsync();
            break;
        case "other":
            time.Offset = TimeSpan.FromDays(-13);
            try { await new Syncer(sync.Options, [new FolderStore(Path.Combine(copies, "Installed 2026-09-12 181500"), $"Documents/{PrimaSync.Folder}/Installed 2026-09-12 181500")], time).CopyAsync(SyncReason.Scheduled); }
            finally { time.Offset = TimeSpan.Zero; }
            break;
        case "busy":
            store.Slow = true;
            using (var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False"))
            {
                connection.Open();
                new SqliteCommand($"INSERT INTO Setting (Key, Value) VALUES ('Preview.Touched', '{DateTime.UtcNow:O}') ON CONFLICT (Key) DO UPDATE SET Value = excluded.Value", connection).ExecuteNonQuery();
            }
            _ = sync.CopyAsync();
            return Results.Text("copying slowly");
        case "fast":
            store.Slow = false;
            return Results.Text("copying at full speed");
        default:
            return Results.Text("none, fresh, old, held, other, busy or fast");
    }
    await sync.RefreshAsync();
    return Results.Text($"{scenario}: {sync.Status.Last?.Made:O} {sync.Status.Message}");
});
app.MapGet("/copies/file", (string path, PreviewPicker picker) =>
{
    picker.NextFile = File.Exists(path) ? path : null;
    return Results.Text(picker.NextFile is null ? "no such file" : $"next pick: {Path.GetFileName(path)}");
});
app.MapGet("/files/next", (string[] path, PreviewFiles files) =>
{
    files.Next = [.. path.Where(File.Exists).Select(p => (Path.GetFileName(p), File.ReadAllBytes(p)))];
    return Results.Text(files.Next.Count == 0 ? "no such file" : $"next pick: {string.Join(", ", files.Next.Select(f => f.Name))}");
});
// Plays a piece's notes in order at a tempo, as if from the piano: for following along. From event "from", "count" of them.
app.MapGet("/keys/piece", async (string id, int? from, int? count, double? bpm, int? skip, PrimaStore store, StandInKeyboard keys) =>
{
    if (await store.GetMeiAsync(id) is not { } mei) return Results.Text("no such piece");

    var events = Prima.Core.Library.ScoreEvents.From(Prima.Core.Music.MeiReader.Read(mei)).Skip(from ?? 0).Take(count ?? 1000).ToList();
    if (events.Count == 0) return Results.Text("nothing to play");

    // Each chord when it's due, as a player would: the follower takes notes as they come.
    var start = events[0].Beat;
    var secondsPerBeat = 60 / (bpm ?? 72);
    var chords = events.Where((_, i) => skip is null || i % skip != skip - 1).Select(e => (At: TimeSpan.FromSeconds((e.Beat - start) * secondsPerBeat + 0.2), e.Pitches)).ToList();
    _ = Task.Run(async () =>
    {
        var began = DateTime.UtcNow;
        foreach (var (at, pitches) in chords)
        {
            var wait = at - (DateTime.UtcNow - began);
            if (wait > TimeSpan.Zero) await Task.Delay(wait);
            keys.Play(pitches, 70, (int)(secondsPerBeat * 800));
        }
    });
    return Results.Text($"playing {chords.Count} chords from bar {events[0].Bar}");
});

app.Run();

/// <summary>Sample history for the preview: weeks of practice that get gradually better, the way the screens expect it.</summary>
static class Seeds
{
    public static async Task Fill(string scenario, PrimaStore store, PrimaSettings settings)
    {
        if (scenario == "empty") return;

        var today = DateOnly.FromDateTime(DateTime.Now);
        (settings.Welcomed, settings.Cue, settings.TimingOffsetMs, settings.TappingSpreadMs, settings.CalibratedOn) = (true, "When I sit down after dinner, I’ll open Prima", 18, 14, today.AddDays(-20));
        await store.SaveAsync(settings);
        if (scenario == "fresh") return;

        var weeks = scenario == "months" ? 13 : 6;
        var rng = new Rng(11);
        var first = today.AddDays(-7 * weeks);
        var notes = new (Clef Clef, int Midi)[] { (Clef.Treble, 60), (Clef.Treble, 67), (Clef.Treble, 72), (Clef.Bass, 53), (Clef.Bass, 48), (Clef.Bass, 43), (Clef.Treble, 64), (Clef.Treble, 65), (Clef.Treble, 69), (Clef.Treble, 71), (Clef.Bass, 50), (Clef.Bass, 52), (Clef.Bass, 55), (Clef.Treble, 74), (Clef.Treble, 76), (Clef.Bass, 45), (Clef.Treble, 62), (Clef.Bass, 57), (Clef.Treble, 77), (Clef.Bass, 41) };
        var cards = new Dictionary<(Clef, int), NoteCard>();
        var scale = Technique.Scale(new Key(0), ScaleKind.Major, 2, HandUse.Right);
        var arpeggio = Technique.Arpeggio(new Key(1), 2, HandUse.Right);
        for (var day = first; day < today; day = day.AddDays(1))
        {
            // Five or six days a week, missing the odd one.
            if (rng.Chance(0.24)) continue;

            var progress = (day.DayNumber - first.DayNumber) / (double)(7 * weeks);
            var at = day.ToDateTime(new TimeOnly(19, 10));
            await store.AddMinutesAsync(day, 13 + rng.Int(11));
            await Passages(store, rng, day, at.AddMinutes(12), progress, 4);
            await Rhythm(store, rng, day, at.AddMinutes(8), progress);
            await TechniqueRuns(store, rng, day, at, progress, scale, "scale", "scales");
            if (day.DayNumber % 3 == 0) await TechniqueRuns(store, rng, day, at.AddMinutes(3), progress, arpeggio, "arpeggio", "arpeggios");
            await NoteAnswers(store, rng, day, at.AddMinutes(5), progress, notes, cards);
        }

        var level = weeks > 6 ? 5 : 4;
        await store.SaveTrackAsync("reading", new ReadingState(level, 3, weeks > 6 ? 76 : 72, [(0.86, true), (0.91, true), (0.83, true)], 0, 1.5));
        await store.SaveTrackAsync("drill:intervals", new DrillTrack(3, 0.92, 0.92, today.AddDays(-2)));
        await store.SaveTrackAsync("drill:chords", new DrillTrack(2, 0.84, 0.84, today.AddDays(-4)));
        await store.SaveTrackAsync("drill:keys", new DrillTrack(4, 0.95, 0.95, today.AddDays(-1)));
        await store.SaveTrackAsync("drill:ledger", new DrillTrack(1, 0.78, 0.78, today.AddDays(-6)));
        // Pieces from the Library, worked on over the last fortnight: a sonatina read in Wait for me, played through at a rising
        // tempo and looped at its hard bars, and another piece tried twice.
        const string sonatina = "pdmx-QmVK4gcjHfrLd24KVX82mzzNM9ACraY2rgb5QewMDRRurt";
        const string elise = "pdmx-QmdXWkWbF5xQQnBwYR2LFiiSDjY7kWswUocDNAwKbeviFe";
        async Task PieceRun(string piece, int daysAgo, int minute, double? tempo, int right, int notes, double share, int from = 1, int? stoppedAt = null, string hands = "both")
        {
            var day = today.AddDays(-daysAgo);
            object measures = tempo is null
                ? new { rightFirstTime = right, notes, wrongKeys = notes - right, apart = 0, seconds = notes * 0.9, from, stopped = stoppedAt is not null, bar = stoppedAt ?? 16, hands }
                : new { inTime = share, right, wrong = (notes - right + 1) / 2, missed = (notes - right) / 2, extra = 0, keptGoing = true, holds = right / 2, letGoEarly = 2, from, stopped = stoppedAt is not null, bar = stoppedAt ?? 16, hands };
            var variant = tempo is null ? "wait" : "in time";
            await store.AddAttemptAsync(new AttemptRecord(0, day.ToDateTime(new TimeOnly(19, minute)), day, "piece", variant, piece, 5, tempo, null, null, "[]", null, JsonSerializer.Serialize(measures), right / (double)notes, right == notes, null));
        }
        await PieceRun(elise, 12, 30, 60, 610, 933, 0.61);
        await PieceRun(elise, 10, 30, 60, 702, 933, 0.72);
        await PieceRun(sonatina, 7, 40, null, 64, 69, 0, hands: "right");
        await PieceRun(sonatina, 6, 40, 60, 71, 95, 0.71);
        await PieceRun(sonatina, 4, 42, 60, 52, 69, 0.66, from: 13, stoppedAt: 15);
        await PieceRun(sonatina, 4, 46, 60, 83, 92, 0.86, from: 13, stoppedAt: 16);
        await PieceRun(sonatina, 2, 40, 72, 80, 95, 0.82);
        await PieceRun(sonatina, 1, 40, 84, 88, 95, 0.91);
        await PieceRun(sonatina, 1, 44, 84, 40, 46, 0.83, from: 13, stoppedAt: 16);

        if (scenario is not ("today" or "summary")) return;

        // Today: the sonatina again, from bar 9 and then through.
        await PieceRun(sonatina, 0, 5, 84, 41, 46, 0.87, from: 9, stoppedAt: 16);
        await PieceRun(sonatina, 0, 9, 84, 86, 95, 0.88);

        // Today: the scale and the notes done, and one passage read with a bar to fix.
        var start = today.ToDateTime(new TimeOnly(DateTime.Now.Hour < 9 ? 7 : 8, 30));
        await store.AddMinutesAsync(today, 9);
        await TechniqueRuns(store, rng, today, start, 1, scale, "scale", "scales");
        await NoteAnswers(store, rng, today, start.AddMinutes(4), 1, notes, cards);
        await Passages(store, rng, today, start.AddMinutes(7), 1, 1, worstBar: 3);
        var plan = DailyPlan.Build(today, settings.DailyMinutes, level, pianoPlays: false);
        await store.SavePlanAsync(today, JsonSerializer.Serialize(plan, PrimaStore.Json));
        var done = scenario == "summary" ? plan.Steps.Select(s => s.Kind) : [StepKind.Technique, StepKind.Notes];
        foreach (var step in done) await store.MarkStepAsync(today, step, shortPlanDone: scenario == "summary");
        if (scenario == "summary") await store.AddMinutesAsync(today, 12);
    }

    private static async Task Passages(PrimaStore store, Rng rng, DateOnly day, DateTime at, double progress, int count, int? worstBar = null)
    {
        for (var i = 0; i < count; i++)
        {
            var level = 2 + (int)(progress * 2.6);
            var tempo = 60 + Math.Round(progress * 12);
            var inTime = Math.Clamp(0.72 + 0.17 * progress + (rng.Double() - 0.5) * 0.12, 0.45, 1);
            var keptGoing = rng.Chance(0.75 + 0.2 * progress);
            var noteCount = 22 + 4 * level;
            var wrong = (int)Math.Round((1 - inTime) * noteCount * 0.45);
            var errors = worstBar is null ? 1 + rng.Int(2) : 3;
            var bar = worstBar ?? 1 + rng.Int(8);
            var measures = new
            {
                inTime, right = noteCount - wrong, wrong, missed = keptGoing ? rng.Int(2) : 3 + rng.Int(3), extra = rng.Int(3), audible = rng.Int(5), off = (int)Math.Round((1 - inTime) * noteCount * 0.5),
                leanMs = -14 + rng.Int(9), leanPercent = -2 - rng.Double() * 3, steadiness = 7 - 2.5 * progress + rng.Double(), perMinute = 26 + 22 * progress + rng.Int(6), keptGoing,
                drift = (rng.Double() - 0.4) * 4, rmsMs = 64 - 22 * progress + rng.Int(10), lost = rng.Int(3), worstBar = bar, worstErrors = errors, bars = 8, notes = noteCount,
            };
            var key = new Key(rng.Int(5) - 2);
            var settings = JsonSerializer.Serialize(new { step = 3, style = "Melody", avoid = (object?)null, key = new { fifths = key.Fifths, minor = key.Minor } });
            var variant = i == count - 1 && day.DayNumber % 4 == 0 ? "ReadAhead" : null;
            await store.AddAttemptAsync(new AttemptRecord(0, at.AddMinutes(i * 1.5), day, "passage", variant, null, level, tempo, (long)(rng.Next() >> 2), settings, "[]", null, JsonSerializer.Serialize(measures), inTime, inTime > 0.97 && keptGoing, null));
        }
    }

    private static async Task Rhythm(PrimaStore store, Rng rng, DateOnly day, DateTime at, double progress)
    {
        foreach (var stage in new[] { "Throughout", "CountInOnly" })
        {
            var accuracy = Math.Clamp(0.8 + 0.12 * progress + (rng.Double() - 0.5) * 0.08, 0.5, 1);
            var measures = new { accuracy, lean = -3.5 + 1.5 * progress + rng.Double(), steadiness = 6.5 - 2 * progress + rng.Double(), drift = stage == "Throughout" ? 0 : 2.5 - 1.5 * progress + rng.Double(), missed = rng.Int(2), extra = rng.Int(2), stage };
            await store.AddAttemptAsync(new AttemptRecord(0, at, day, "rhythm", stage, null, 3, 80, null, null, "[]", null, JsonSerializer.Serialize(measures), accuracy, measures.missed == 0 && measures.extra == 0, null));
            at = at.AddMinutes(1);
        }
    }

    private static async Task TechniqueRuns(PrimaStore store, Rng rng, DateOnly day, DateTime at, double progress, TechniqueItem item, string kind, string drill)
    {
        var tempo = Math.Round(76 + 12 * progress);
        for (var run = 0; run < 3; run++)
        {
            var sd = 9.5 - 3.5 * progress + rng.Double();
            var bpm = tempo * 2;
            var hand = new { IoiSdMs = sd / 100 * 60_000 / bpm, IoiSdPercent = sd, PlainIoiSdMs = sd / 100 * 60_000 / bpm * 1.2, Bpm = bpm, CrossingMs = 22 - 12 * progress + rng.Int(6), SeamMs = 8 + rng.Int(5), VelocitySd = 9 - 3 * progress + rng.Double(), LegatoMs = -6 + rng.Int(9) };
            var measures = new { valid = true, right = hand, left = (object?)null, sync = (double?)null, item = item.Id, hands = "Right" };
            await store.AddAttemptAsync(new AttemptRecord(0, at.AddSeconds(run * 40), day, kind, "Right", item.Id, 3, tempo, null, null, "[]", null, JsonSerializer.Serialize(measures), sd, true, null));
        }
        await store.SaveTrackAsync($"technique:{drill}:{item.Id}:Right", new TechniqueState(tempo, 92, [9.6, 10.1, 9.2], DateOnly.FromDateTime(DateTime.Now).AddDays(-40), [7.1, 6.8, 6.4], 0, tempo - 4));
    }

    private static async Task NoteAnswers(PrimaStore store, Rng rng, DateOnly day, DateTime at, double progress, (Clef Clef, int Midi)[] notes, Dictionary<(Clef, int), NoteCard> cards)
    {
        // New notes come in over the weeks; the low bass ones stay the hardest.
        var known = Math.Min(notes.Length, 3 + (int)(progress * notes.Length));
        for (var i = 0; i < 12; i++)
        {
            var (clef, midi) = notes[rng.Int(known)];
            var hard = clef == Clef.Bass && midi < 46 || midi > 75;
            var right = rng.Chance(hard ? 0.62 : 0.9);
            var ms = (hard ? 2600 : 1700) - 700 * progress + rng.Int(500);
            var card = NoteSchedule.Answer(cards.TryGetValue((clef, midi), out var c) ? c : new NoteCard(clef, midi, 1, day, day, null), right, ms < 1500, day);
            cards[(clef, midi)] = card;
            await store.SaveAnswerAsync(card, new NoteAnswer(new DateTimeOffset(at.AddSeconds(i * 6)), clef, midi, right, ms), right ? midi : midi + 2, "notes");
        }
    }
}

/// <summary>The preview's clock: the real one, set back by /copies/old for a copy days old.</summary>
sealed class PreviewClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}

/// <summary>The preview's own copies, in a folder; slowed by /copies/busy, a little at a time, so a copy's progress can be seen.</summary>
sealed class PreviewStore(FolderStore folder) : ISyncStore
{
    public FolderStore Folder => folder;

    public bool Slow { get; set; }

    public string Name => folder.Name;

    public bool SurvivesUninstall => folder.SurvivesUninstall;

    public Task<bool> ConnectAsync(CancellationToken ct) => folder.ConnectAsync(ct);

    public Task<IReadOnlyList<StoredObject>> ListAsync(string prefix, CancellationToken ct) => folder.ListAsync(prefix, ct);

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct) => folder.OpenReadAsync(key, ct);

    public Task WriteAsync(string key, Stream content, CancellationToken ct) => folder.WriteAsync(key, Slow ? new Trickle(content, this) : content, ct);

    public Task DeleteAsync(string key, CancellationToken ct) => folder.DeleteAsync(key, ct);

    /// <summary>A stream read 16 KB at a time, two fifths of a second apart, while the store is slow.</summary>
    private sealed class Trickle(Stream inner, PreviewStore store) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position { get => inner.Position; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, Math.Min(count, 16384));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (store.Slow) await Task.Delay(400, cancellationToken);
            return await inner.ReadAsync(buffer[..Math.Min(buffer.Length, 16384)], cancellationToken);
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing) inner.Dispose();
            base.Dispose(disposing);
        }
    }
}

/// <summary>
/// The preview's pickers: the folder picker picks the whole of "copies" (a folder for each install, as Documents/Prima backups is
/// on the tablet), and the file picker the file /copies/file named, once.
/// </summary>
sealed class PreviewPicker(string root) : ISyncPicker
{
    public string? NextFile { get; set; }

    public Task<IReadOnlyList<ISyncStore>> PickFolderAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ISyncStore>>(Directory.Exists(root)
        ? [.. Directory.GetDirectories(root).Where(d => Directory.Exists(Path.Combine(d, "copies"))).Order(StringComparer.Ordinal)
            .Select(d => new FolderStore(d, $"Documents/{PrimaSync.Folder}/{Path.GetFileName(d)}"))]
        : []);

    public Task<string?> PickFileAsync(string folder, CancellationToken ct)
    {
        if (NextFile is not { } picked) return Task.FromResult<string?>(null);
        NextFile = null;
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, Path.GetFileName(picked));
        File.Copy(picked, path, overwrite: true);
        return Task.FromResult<string?>(path);
    }
}

/// <summary>The preview's file picker: it hands over whatever /files/next set (one path or several), once.</summary>
sealed class PreviewFiles : IFiles
{
    public List<(string Name, byte[] Data)> Next { get; set; } = [];

    public Task<bool> OfferAsync(string path, string title) => Task.FromResult(false);

    public Task<(string Name, byte[] Data)?> PickAsync()
    {
        (string Name, byte[] Data)? next = Next.Count > 0 ? Next[0] : null;
        Next = [];
        return Task.FromResult(next);
    }

    public Task<IReadOnlyList<(string Name, byte[] Data)>> PickManyAsync()
    {
        IReadOnlyList<(string Name, byte[] Data)> next = Next;
        Next = [];
        return Task.FromResult(next);
    }
}
