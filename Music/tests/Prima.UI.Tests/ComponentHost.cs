using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Playground.AI.Assist;
using Playground.Updates;
using Prima.Core.Keyboard;
using Prima.Core.Music;
using Prima.Core.Timing;
using Prima.Core.Transcription;
using Prima.UI.Host;
using Prima.UI.Storage;
using Prima.UI.Transcription;

namespace Prima.UI.Tests;

internal sealed class ComponentHost : IAsyncDisposable
{
    // The data file in a folder of the test's own, so the files kept beside it (imported PDFs in "library", what converting made)
    // are the test's own too: in the temporary folder itself, a test restoring a copy replaced another's PDFs as it ran.
    private readonly string folder;
    private readonly string database;
    public BunitContext Context { get; } = new();
    public BrowserCalls Browser { get; } = new();
    public SystemBars Bars { get; } = new();
    public FakeClaude Claude { get; } = new();
    public TestConversionRenderer Renderer { get; } = new();
    public TestConversionHost ConversionHost { get; } = new();
    public ConversionJobs Jobs { get; }
    public PrimaStore Store { get; }
    public string DatabasePath => database;
    /// <summary>What the components logged as problems, in a file of this test's own.</summary>
    public ProblemLog Problems { get; } = new(Path.Combine(Path.GetTempPath(), $"prima-ui-{Guid.NewGuid():N}.errors.log"));

    // bUnit waits a second by default for what a page draws, and a page that reads the store as it opens takes longer than that
    // now and then with every test running at once on a busy machine (a release's runner, say): such a test then failed saying
    // nothing about the page. Ten seconds for every wait; one that passes waits no longer than it did.
    static ComponentHost() => BunitContext.DefaultWaitTimeout = TimeSpan.FromSeconds(10);

    /// <param name="safeguard">What keeps the data before an update, in place of Prima's copies: a test's own, one that fails, say.</param>
    /// <param name="copies">Where Prima's copies go, in place of a temporary folder: a store of the test's own.</param>
    /// <param name="keyboard">The piano, in place of none.</param>
    /// <param name="clock">The clock, in place of a stopwatch: one a test sets, say.</param>
    public ComponentHost(ILibraryBundle? bundle = null, IJSRuntime? js = null, IUpdateSafeguard? safeguard = null, Playground.Sync.ISyncStore? copies = null, IKeyboard? keyboard = null, IClock? clock = null)
    {
        folder = Path.Combine(Path.GetTempPath(), $"prima-ui-{Guid.NewGuid():N}");
        database = Path.Combine(folder, $"{Path.GetFileName(folder)}.db");
        Directory.CreateDirectory(folder);
        // Where the copies go: a store of the test's own, or, without one, a temporary folder in the copies' work folder.
        if (copies is not null) Context.Services.AddSingleton(copies);
        if (keyboard is not null) Context.Services.AddSingleton(keyboard);
        if (clock is not null) Context.Services.AddSingleton(clock);
        Context.Services.AddSingleton(Problems);
        Context.Services.AddSingleton<ILoggerFactory>(new KeptLogs(new ProblemLogProvider(Problems)));
        Context.Services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        Context.Services.AddSingleton<IJSRuntime>(js ?? Browser);
        Context.Services.AddSingleton<ISystemBars>(Bars);
        Context.Services.AddSingleton<IClaude>(Claude);
        Context.Services.AddSingleton<IConversionRenderer>(Renderer);
        Context.Services.AddSingleton<IConversionHost>(ConversionHost);
        // Checking for no release clears the stand-in's download folder. Give each host its own.
        Context.Services.AddStandInUpdates(new UpdateOptions(Path.GetFileNameWithoutExtension(database), "prima.apk"), "Prima");
        if (bundle is not null) Context.Services.AddSingleton(bundle);
        Context.Services.AddPrima(database);
        // Registered after Prima's own, so it's the one the updater is given.
        if (safeguard is not null) Context.Services.AddSingleton(safeguard);
        Store = Context.Services.GetRequiredService<PrimaStore>();
        // A test starts without the routines that come with Prima, as if they'd been put in and taken away; StandardRoutineTests
        // puts them in.
        Store.SaveTrackAsync(Prima.UI.Routines.RoutineService.StandardTrack, Prima.UI.Routines.BuiltInRoutines.All.Select(r => r.StandardKey!).ToList()).GetAwaiter().GetResult();
        Jobs = Context.Services.GetRequiredService<ConversionJobs>();
        ConversionHost.Run = Jobs.RunAsync;
    }

    // The test piece: a bar, or so many, each a whole note. A PDF has no notes unless they've been read (read).
    public async Task<PieceRecord> AddPiece(bool pdf = false, bool bundled = false, int bars = 1, bool read = false)
    {
        var piece = new PieceRecord("test", bundled ? "bundle" : "import", "Test piece", "", null, pdf ? "pdf" : "mei", bundled ? "score.pdf" : null, null,
            1, 1, null, 1, null, null, null, null, null, null, 72, null, null, DateTimeOffset.Now, null);
        var score = new Score(new Prima.Core.Music.Key(0), new Meter(4, 4),
            [.. Enumerable.Range(1, bars).Select(n => new Bar(n, [new Voice(1, [new Notes($"n{n}", 0, 1920, [new Tone($"t{n}", new Spelled(Step.C, 0, 4))])])]))]);
        await Store.SavePieceAsync(piece, pdf && !read ? null : MeiWriter.Write(score), []);
        await Context.Services.GetRequiredService<IAssistKeyStore>().SetAsync("test-key");
        return piece;
    }

    public async ValueTask DisposeAsync()
    {
        var downloadFolder = Context.Services.GetRequiredService<StandInUpdates>().DownloadFolder;
        await Context.DisposeAsync();
        if (ConversionHost.Execution is { IsCompleted: false } execution)
        {
            await Jobs.CancelAsync(ConversionHost.Started[^1]);
            await execution;
        }
        // Let the page's queued position/layout writes finish before removing its test database.
        await Store.GetSettingsAsync();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, ForeignKeys = true }.ToString());
        SqliteConnection.ClearPool(connection);
        // The test's folder, its data file with it. A file the machine still holds a moment (scanning a new file, say) is waited
        // for a little, then left to the temporary folder's own clean-up: tidying up isn't what a test tests.
        for (var tries = 1; Directory.Exists(folder); tries++)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (tries == 5) break;
                await Task.Delay(100);
            }
        }
        Problems.Clear();
        if (Directory.Exists(downloadFolder))
        {
            foreach (var file in Directory.EnumerateFiles(downloadFolder)) File.Delete(file);
            Directory.Delete(downloadFolder);
        }
    }
}

/// <summary>Loggers that keep warnings and errors in a problem log, as the hosts' do.</summary>
internal sealed class KeptLogs(ILoggerProvider provider) : ILoggerFactory
{
    public ILogger CreateLogger(string categoryName) => provider.CreateLogger(categoryName);

    public void AddProvider(ILoggerProvider other)
    {
    }

    public void Dispose()
    {
    }
}

/// <summary>A piano that isn't plugged in until it is (or is from the start), with a key played when a test says.</summary>
/// <param name="takesNotes">Whether it plays notes the tablet sends it (Listen, play along), once it's plugged in.</param>
internal sealed class TestPiano(bool plugged = false, bool takesNotes = false) : IKeyboard
{
    public string? Name { get; private set; } = plugged ? "P-225B" : null;

    public bool CanSend => takesNotes && Name is not null;

    public SensingJitter Sensing { get; } = new();

    public event Action<MidiEvent>? Received;

    public event Action? Changed;

    /// <summary>What Prima sent it.</summary>
    public List<byte[]> Sent { get; } = [];

    public void Send(byte[] message, long atNs) => Sent.Add(message);

    public void Silence()
    {
    }

    public void Plug()
    {
        Name = "P-225B";
        Changed?.Invoke();
    }

    public void Play(int midi, long atNs) => Received?.Invoke(new MidiEvent(MidiKind.NoteOn, 1, midi, 80, atNs));

    public void Release(int midi, long atNs) => Received?.Invoke(new MidiEvent(MidiKind.NoteOff, 1, midi, 0, atNs));
}

/// <summary>A clock that says the time a test sets.</summary>
internal sealed class SetClock : IClock
{
    public long NowNs { get; set; }
}

internal sealed class SystemBars : ISystemBars
{
    public List<bool> Shown { get; } = [];
    public void Show(bool shown) => Shown.Add(shown);
}

internal abstract class BrowserStub
{
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, default, args);
    public abstract ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args);
}

internal sealed class BrowserCalls : BrowserStub, IJSRuntime, IJSObjectReference
{
    public bool FailNextLook { get; set; }
    public List<(string Look, string Accent)> AppliedLooks { get; } = [];
    public List<bool> Fullscreen { get; } = [];
    public List<(ElementReference Element, string? Id)> Outlines { get; } = [];
    public List<ElementReference> ShownPdfs { get; } = [];
    /// <summary>The sections Settings brought into view, by id, and the first of them once it's asked for.</summary>
    public List<string> ShownSections { get; } = [];
    public TaskCompletionSource<string> SectionShown { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public List<JsonElement> BarChoices { get; } = [];
    public List<ElementReference> BarStrips { get; } = [];
    /// <summary>Held, the piece's listening to keys (its last step setting itself up) and full screen wait for it.</summary>
    public Task? ListenKeysReady { get; set; }
    public int ListenKeysCalls { get; private set; }
    public Task? FullScreenReady { get; set; }
    /// <summary>Held, every script module (turns.js, bars.js, the sheet's) is still loading.</summary>
    public Task? ImportsReady { get; set; }
    public Exception? CutError { get; set; }
    public int Cuts { get; private set; }
    public Prima.UI.Components.PdfPages.SystemCut[]? CutResult { get; set; }
    public double[] Profile { get; set; } = [];
    public List<int> ProfiledPages { get; } = [];
    public Task? ProfileReady { get; set; }
    public double[] PageRatios { get; set; } = [0.75];
    /// <summary>What sheets gave Verovio to engrave: the music, and the options with it.</summary>
    public List<(string Mei, JsonElement Options)> Renders { get; } = [];
    public List<JsonElement> CursorPaths { get; } = [];
    /// <summary>
    /// The click's beats as moving cursors and count-ins were given them, in order: "cursorStart" with the ms until the music's
    /// first moment, "cursorShift" and the count-in's "shift" with how far they were moved.
    /// </summary>
    public List<(string Call, double Ms)> BeatTimes { get; } = [];
    /// <summary>What sheets were asked to do with their marks, in order: showMarks, markLive, clearMarks.</summary>
    public List<string> Marks { get; } = [];
    public string[] LastMarkKinds { get; private set; } = [];
    /// <summary>The notes marked as they're played (markLive), by id, in order.</summary>
    public List<string> MarkedLive { get; } = [];
    /// <summary>The notes' names sheets were given to print, in order: each note's [id, name], or none.</summary>
    public List<string[][]?> NamesGiven { get; } = [];
    /// <summary>
    /// What sheets' pen layers were asked, in order: "penStart" with the marks given (nothing after it for none), "penUse" with its
    /// tool (nothing after it out of pen mode), each of those two ending " (stylus)" with stylus mode on; "penKey" with the key's
    /// fifths, "penUndo", "penRedo".
    /// </summary>
    public List<string> Pen { get; } = [];
    /// <summary>What's this turned on (true) and off, in order, and sheets told it had.</summary>
    public List<bool> Explaining { get; } = [];
    public List<bool> SheetsExplaining { get; } = [];
    /// <summary>
    /// A whole piece's sheet says it's drawn as soon as it's asked to draw, as a short piece's is. Off, nothing is said: the paper
    /// waits, and a test says how far the drawing has got itself (the sheet's Progress).
    /// </summary>
    public bool DrawsPieces { get; set; } = true;
    /// <summary>How many times a sheet was told to stop drawing, and to draw the rest.</summary>
    public int SheetStops { get; private set; }
    public int SheetRests { get; private set; }
    /// <summary>How many times a Library list, drawn, was scrolled to where it was left, and how many times one was left.</summary>
    public int ListsPlaced { get; private set; }
    public int ListsLeft { get; private set; }
    /// <summary>The steps back the page was asked to take (history.go), as the way back asks them.</summary>
    public List<int> WentBack { get; } = [];

    public override async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (identifier == "primaProblems.take") return (TValue)(object)"[]";
        if (identifier == "showLook" && args is [string look, string accent])
        {
            if (FailNextLook)
            {
                FailNextLook = false;
                throw new JSException("Page was not ready.");
            }
            AppliedLooks.Add((look, accent));
        }
        if (identifier == "listenKeys") ListenKeysCalls++;
        if (identifier == "listenKeys" && ListenKeysReady is not null) await ListenKeysReady;
        if (identifier == "import" && ImportsReady is not null) await ImportsReady;
        if (identifier is "import" or "listenKeys") return (TValue)(object)this;
        if (identifier == "fullScreen")
        {
            Fullscreen.Add((bool)args![0]!);
            // Held once: leaving full screen as the page goes doesn't wait for it.
            if (FullScreenReady is { } ready)
            {
                FullScreenReady = null;
                await ready;
            }
        }
        if (identifier == "outline") Outlines.Add(((ElementReference)args![0]!, (string?)args[1]));
        if (identifier == "render")
        {
            var options = JsonSerializer.SerializeToElement(args![2]);
            lock (Renders) Renders.Add(((string)args[1]!, options));
            if (DrawsPieces && options.GetProperty("layout").GetString() != "line" && args[3] is DotNetObjectReference<Prima.UI.Components.Sheet> sheet) await sheet.Value.Progress(1, 1, "done");
        }
        if (identifier is "showMarks" or "markLive" or "clearMarks") lock (Marks) Marks.Add(identifier);
        if (identifier == "showMarks") LastMarkKinds = [.. JsonSerializer.SerializeToElement(args![1]).EnumerateArray().Select(m => m.GetProperty("kind").GetString()!)];
        if (identifier == "markLive") lock (MarkedLive) MarkedLive.AddRange(JsonSerializer.SerializeToElement(args![1]).EnumerateArray().Select(m => m.GetProperty("id").GetString()!));
        if (identifier == "names") lock (NamesGiven) NamesGiven.Add((string[][]?)args![1]);
        if (identifier is "penStart" or "penUse" or "penKey" or "penUndo" or "penRedo" or "penStop")
        {
            var asked = identifier is "penStart" or "penUse" or "penKey" ? $"{identifier} {args![1]}".TrimEnd() : identifier;
            // Stylus mode, given with the marks or with the tool's choices: said after them.
            if (identifier is "penStart" or "penUse" && JsonSerializer.SerializeToElement(args![2]).TryGetProperty("stylus", out var stylus) && stylus.ValueKind == JsonValueKind.True)
                asked += " (stylus)";
            lock (Pen) Pen.Add(asked);
        }
        if (identifier is "on" or "off") lock (Explaining) Explaining.Add(identifier == "on");
        if (identifier == "explain") lock (SheetsExplaining) SheetsExplaining.Add((bool)args![1]!);
        if (identifier == "cursorStart" && args?.ElementAtOrDefault(7) is { } path)
            CursorPaths.Add(JsonSerializer.SerializeToElement(path));
        if (identifier is "cursorStart" or "cursorShift" or "shift")
            lock (BeatTimes) BeatTimes.Add((identifier, Convert.ToDouble(args![1], System.Globalization.CultureInfo.InvariantCulture)));
        if (identifier == "stop") SheetStops++;
        if (identifier == "rest") SheetRests++;
        if (identifier == "show" && args is null or []) ListsPlaced++;
        if (identifier == "leave") ListsLeft++;
        if (identifier == "history.go") WentBack.Add(Convert.ToInt32(args![0], System.Globalization.CultureInfo.InvariantCulture));
        if (identifier == "show" && args?.Length == 7) ShownPdfs.Add((ElementReference)args[0]!);
        if (identifier == "show" && args is [string section])
        {
            ShownSections.Add(section);
            SectionShown.TrySetResult(section);
        }
        if (identifier == "show" && args?.Length == 4)
        {
            BarStrips.Add((ElementReference)args[1]!);
            BarChoices.Add(JsonSerializer.SerializeToElement(args[3]));
        }
        if (identifier == "cut")
        {
            Cuts++;
            if (CutError is { } error) throw error;
            return (TValue)(object)(CutResult ?? [new([1, 2, 3], "blob:test", [0.1, 0.5, 0.9], new(0.08, 0.1, 0.84, 0.3))]);
        }
        if (identifier == "open") return JsonSerializer.Deserialize<TValue>(JsonSerializer.Serialize(new { Pages = PageRatios.Length, Ratios = PageRatios }))!;
        if (identifier == "thumbnail") return (TValue)(object)"blob:thumbnail";
        if (identifier == "profile")
        {
            ProfiledPages.Add((int)args![1]!);
            if (ProfileReady is not null) await ProfileReady;
            return (TValue)(object)Profile;
        }
        if (identifier == "pageWidth") return (TValue)(object)900.0;
        if (identifier == "size") return (TValue)(object)new double[] { 1000, 600 };
        return default!;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed class FakeClaude : IClaude
{
    public Exception? Error { get; set; }
    public bool WaitForCancellation { get; set; }
    public bool WasCancelled { get; private set; }
    public AnswerKind Kind { get; set; } = AnswerKind.OutOfCredit;
    public int Calls { get; private set; }
    public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool SuccessfulReading { get; set; }
    public int? RecheckOctave { get; set; }
    public int FullReadingOctave { get; set; } = 4;
    public bool CostKnown { get; set; } = true;
    public bool FinalTie { get; set; }
    public List<ChunkToRead> Requests { get; } = [];
    public string ProviderId => "test-provider";

    public async Task<Answer<TAnswer>> AskAsync<TInput, TAnswer>(AssistTask<TInput, TAnswer> task, TInput input, CancellationToken ct = default)
    {
        Calls++;
        Asked.TrySetResult();
        if (input is ChunkToRead sent) Requests.Add(sent);
        if (WaitForCancellation)
        {
            try { await Task.Delay(Timeout.Infinite, ct); }
            catch (OperationCanceledException)
            {
                WasCancelled = true;
                throw;
            }
        }
        if (Error is { } error) throw error;
        if (SuccessfulReading && input is ChunkToRead chunk)
        {
            var bars = chunk.OwnedSourceBars.Select((_, i) => new ReadBar(i + 1, 0, 4, 4, false, BarEnd.Normal, 0,
                new[] { 1, 2 }.Select(staff => new ReadStaff(staff, staff == 1 ? ReadClef.Treble : ReadClef.Bass,
                    [new ReadVoice(1, [new ReadEvent(ReadKind.Note, [new ReadPitch(Step.C, Accidental.None, (chunk.CurrentBar is not null ? RecheckOctave ?? FullReadingOctave : FullReadingOctave) + 1 - staff, FinalTie && staff == 1 && i == chunk.OwnedSourceBars.Count - 1, 0)],
                        NoteValue.Whole, 0, 0, false, false, Articulation.None, [], 0, ReadClef.None)])])).ToArray())).ToArray();
            return new Answer<TAnswer>(AnswerKind.Answered, (TAnswer)(object)new SystemReading(bars, []), "", [], Usage.None with { CostKnown = CostKnown });
        }
        return new Answer<TAnswer>(Kind, default, "Test API failure", [], new Usage(0, 0, 0, 0, 0, TimeSpan.Zero) { CostKnown = CostKnown });
    }

    public Task<Answer<string>> TestAsync(CancellationToken ct = default) => throw new NotSupportedException();
}

internal sealed class TestConversionRenderer : IConversionRenderer
{
    public Exception? CropError { get; set; }
    public Task<string?> UnavailableReasonAsync(CancellationToken ct) => Task.FromResult<string?>(null);
    public Task<byte[]> CropAsync(byte[] pdf, int page, SourceRectangle bounds, int width, CancellationToken ct) =>
        CropError is { } error ? Task.FromException<byte[]>(error) : Task.FromResult<byte[]>([1, 2, 3]);
    public Task<byte[]> EngraveAsync(string mei, int widthPx, CancellationToken ct) => Task.FromResult<byte[]>([4, 5, 6]);
}

internal sealed class TestConversionHost : IConversionHost
{
    public Func<string, CancellationToken, Task> Run { get; set; } = null!;
    public List<string> Started { get; } = [];
    public Task? Execution { get; private set; }
    public Exception? StartError { get; set; }
    public Task StartAsync(string jobId)
    {
        if (StartError is { } error) return Task.FromException(error);
        Started.Add(jobId);
        Execution = Run(jobId, default);
        return Task.CompletedTask;
    }
}
