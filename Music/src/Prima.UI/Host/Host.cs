using System.Diagnostics;
using Playground.AI.Assist;
using Prima.Core.Keyboard;
using Prima.Core.Timing;

namespace Prima.UI.Host;

/// <summary>The system's monotonic clock, in nanoseconds: the one MIDI timestamps and the click's audio timestamps use.</summary>
public interface IClock
{
    long NowNs { get; }
}

/// <summary>
/// The piano over MIDI, as the host provides it: the tablet's USB MIDI, or the preview's simulated keyboard. Messages arrive on a
/// background thread with their timestamps on <see cref="IClock"/>.
/// </summary>
public interface IKeyboard
{
    /// <summary>The connected piano's name, or null when none is plugged in.</summary>
    string? Name { get; }

    /// <summary>Whether Prima can send notes to the piano (its MIDI in), for Duet, Hear first, Listen and play back and the click on the piano.</summary>
    bool CanSend { get; }

    /// <summary>Active Sensing's arrivals, for the MIDI path's jitter.</summary>
    SensingJitter Sensing { get; }

    /// <summary>Raised on a background thread for each note and controller message from the piano.</summary>
    event Action<MidiEvent>? Received;

    /// <summary>Raised when the piano is plugged in or out.</summary>
    event Action? Changed;

    /// <summary>Sends a message to the piano to sound at <paramref name="atNs"/> on the system clock (at once if that's past).</summary>
    void Send(byte[] message, long atNs);

    /// <summary>Drops what's waiting to be sent and silences Prima's notes on the piano.</summary>
    void Silence();
}

/// <summary>
/// The click on the tablet's speaker, as the host renders it. Beat 0 is the count-in's first beat. Beat times are on
/// <see cref="IClock"/>, as best known now: the audio timestamp makes them exact once the audio has settled.
/// </summary>
public interface IClick
{
    bool Running { get; }

    /// <summary>True while beat times are estimates, before the audio has a timestamp.</summary>
    bool Approximate { get; }

    /// <summary>
    /// Whether the click's audio can go to the piano itself now: the piano is plugged in by USB, and the system lists it as an
    /// audio output (the P-225 is a USB audio interface as well as MIDI), so the click is heard in its headphones.
    /// </summary>
    bool CanPlayOnPiano { get; }

    /// <summary>
    /// Starts clicking to <paramref name="plan"/>, beat 0 a moment from now, at <paramref name="volume"/> (0 to 1): to the piano's
    /// audio when <paramref name="onPiano"/> and it can, otherwise wherever the system sends audio.
    /// </summary>
    void Start(ClickPlan plan, ClickSoundKind sound, double volume, bool onPiano);

    void Stop();

    /// <summary>When beat <paramref name="beat"/> sounds, or sounded, in ns on the system clock.</summary>
    long BeatTime(int beat);
}

/// <summary>A clock for hosts without a system one: a stopwatch from when the app started.</summary>
public sealed class StopwatchClock : IClock
{
    private readonly Stopwatch watch = Stopwatch.StartNew();

    public long NowNs => watch.Elapsed.Ticks * 100;
}

/// <summary>No piano: for a host that can't reach one.</summary>
public sealed class NoKeyboard : IKeyboard
{
    public string? Name => null;

    public bool CanSend => false;

    public SensingJitter Sensing { get; } = new();

    public event Action<MidiEvent>? Received { add { } remove { } }

    public event Action? Changed { add { } remove { } }

    public void Send(byte[] message, long atNs)
    {
    }

    public void Silence()
    {
    }
}

/// <summary>
/// A click with no sound: the grid only, from the clock. The preview uses it, and it's the fallback without audio. Given a
/// <see cref="Settling"/> time it acts as the tablet's does until its audio's timestamp comes: for that long after it starts, its
/// beats are guessed <see cref="Delay"/> early and it says they're Approximate.
/// </summary>
public sealed class GridClick(IClock clock) : IClick
{
    private long startNs;
    private ClickPlan? plan;

    public bool Running { get; private set; }

    /// <summary>How long after it starts its beats' times are guesses: none, unless the preview or a test asks.</summary>
    public TimeSpan Settling { get; set; }

    /// <summary>How much earlier than the beats sound the guess has them: the speaker's delay.</summary>
    public TimeSpan Delay { get; set; }

    public bool Approximate => Running && clock.NowNs < startNs - Click.LeadNs + Settling.Ticks * 100;

    public bool CanPlayOnPiano => false;

    public void Start(ClickPlan plan, ClickSoundKind sound, double volume, bool onPiano) => (startNs, this.plan, Running) = (clock.NowNs + Click.LeadNs, plan, true);

    public void Stop() => Running = false;

    public long BeatTime(int beat) => startNs + (long)Math.Round(plan?.Offset(beat) ?? 0) - (Approximate ? Delay.Ticks * 100 : 0);
}

/// <summary>
/// The tablet's own speaker, for music without the piano: a MIDI file played by the system's own synthesizer, as a piece's opening
/// is heard from the Library when no piano is plugged in.
/// </summary>
public interface ISpeaker
{
    /// <summary>Whether the host can play a MIDI file at all.</summary>
    bool CanPlay { get; }

    /// <summary>Plays a Standard MIDI File from the start, stopping whatever was playing.</summary>
    void Play(byte[] midi);

    /// <summary>Stops what's playing, if anything.</summary>
    void Stop();
}

/// <summary>No speaker for music: for a host without one.</summary>
public sealed class NoSpeaker : ISpeaker
{
    public bool CanPlay => false;

    public void Play(byte[] midi)
    {
    }

    public void Stop()
    {
    }
}

/// <summary>Files outside the app: sending an export somewhere, and picking a file (music to import).</summary>
public interface IFiles
{
    /// <summary>Offers a file to be saved or sent elsewhere (the tablet's share sheet), as it is; false where the host can't.</summary>
    Task<bool> OfferAsync(string path, string title);

    /// <summary>Lets the owner pick a file; its name and bytes, or null if none was picked or the host can't.</summary>
    Task<(string Name, byte[] Data)?> PickAsync();

    /// <summary>Lets the owner pick any number of files; their names and bytes, none if none were picked or the host can't.</summary>
    Task<IReadOnlyList<(string Name, byte[] Data)>> PickManyAsync();
}

/// <summary>No files outside the app: for a host without them, like the preview.</summary>
public sealed class NoFiles : IFiles
{
    public Task<bool> OfferAsync(string path, string title) => Task.FromResult(false);

    public Task<(string Name, byte[] Data)?> PickAsync() => Task.FromResult<(string, byte[])?>(null);

    public Task<IReadOnlyList<(string Name, byte[] Data)>> PickManyAsync() => Task.FromResult<IReadOnlyList<(string, byte[])>>([]);
}

/// <summary>The tablet's own bars, status along the top and navigation along the bottom: hidden for full screen, where the host can.</summary>
public interface ISystemBars
{
    /// <summary>Shows the bars, or hides them (a swipe from the edge brings them back for a moment).</summary>
    void Show(bool shown);
}

/// <summary>No bars of its own to hide: for a host without them, like the preview.</summary>
public sealed class NoSystemBars : ISystemBars
{
    public void Show(bool shown)
    {
    }
}

/// <summary>The Library's bundled music: the manifest and the files it names (built by Music/tools/Prima.Library).</summary>
public interface ILibraryBundle
{
    /// <summary>The bundle's manifest, or null when the app was built without one.</summary>
    Task<Prima.Core.Library.LibraryManifest?> ManifestAsync();

    /// <summary>A bundled file's bytes, by its path in the manifest.</summary>
    Task<byte[]?> ReadAsync(string path);
}

/// <summary>No bundle: the Library holds only what's imported.</summary>
public sealed class NoBundle : ILibraryBundle
{
    public Task<Prima.Core.Library.LibraryManifest?> ManifestAsync() => Task.FromResult<Prima.Core.Library.LibraryManifest?>(null);

    public Task<byte[]?> ReadAsync(string path) => Task.FromResult<byte[]?>(null);
}

/// <summary>A bundle in a folder on disk: the preview's, from artifacts/library.</summary>
public sealed class FolderBundle(string folder) : ILibraryBundle
{
    public async Task<Prima.Core.Library.LibraryManifest?> ManifestAsync()
    {
        var path = Path.Combine(folder, "manifest.json");
        return File.Exists(path) ? Prima.Core.Library.LibraryManifest.Read(await File.ReadAllTextAsync(path)) : null;
    }

    public async Task<byte[]?> ReadAsync(string path)
    {
        var full = Path.GetFullPath(Path.Combine(folder, path));
        return full.StartsWith(Path.GetFullPath(folder), StringComparison.Ordinal) && File.Exists(full) ? await File.ReadAllBytesAsync(full) : null;
    }
}

/// <summary>
/// Where the tablet takes a Claude key in: a file a computer copies into Prima's folder over USB (<c>adb push claude-key.txt
/// /sdcard/Android/data/com.saphyiere.prima/files/</c>), moved into the key store and deleted. Prima looks for it when it opens,
/// and when Settings asks.
/// </summary>
public sealed class ClaudeKeyFile(string path)
{
    public string Path => path;

    /// <summary>
    /// What became of the last file found since Prima opened, for Settings: taken in, or why not. A later look that finds no file
    /// leaves it, so a page drawn twice (the preview's) still says what happened.
    /// </summary>
    public KeyImport? Found { get; private set; }

    public async Task<KeyImport> ImportAsync(IAssistKeyStore keys)
    {
        KeyImport result;
        try
        {
            result = await AssistKey.ImportAsync(path, keys);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            result = new KeyImport(KeyImportResult.NotAKey, $"{AssistKey.FileName} couldn't be read: {e.Message}");
        }

        if (result.Result != KeyImportResult.NoFile) Found = result;
        return result;
    }
}

/// <summary>A Claude key kept in memory, for a host without secure storage (the preview): gone when it stops.</summary>
public sealed class MemoryKeyStore : IAssistKeyStore
{
    private string? key;

    public Task<string?> GetAsync() => Task.FromResult(key);

    public Task SetAsync(string value) => Task.FromResult(key = value);

    public Task RemoveAsync() => Task.FromResult(key = null);
}
