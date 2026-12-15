using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.JSInterop;
using Prima.Core.Generation;
using Prima.Core.Library;
using Prima.Core.Music;
using Prima.UI.Host;
using Prima.UI.Storage;

namespace Prima.UI.Library;

/// <summary>
/// Brings music into the Library. Bundled pieces (Prima's own) come prepared (the Library tool engraved, split, graded and cut them
/// when the bundle was built), so the first time the Library opens they're only stored, in the background; a PDF is listed as it
/// is. Those kept out (all of them after Settings' Remove library, or one removed by hand) aren't, until they're put back. A
/// collection the tool built for this tablet alone (its local collection, a few zips) is stored the same way when it's imported. An
/// imported file goes through Verovio to MEI in the web view, and is then numbered, cut and graded away from the screen's thread.
/// The written exercises are pieces too, from their own folder of the bundle (<see cref="ExercisePieces"/>): stored the same way,
/// as exercises, which the Library doesn't list and nothing takes out of it.
/// </summary>
public sealed class LibraryPrep(PrimaStore store, ILibraryBundle bundle, IJSRuntime js)
{
    /// <summary>The written exercises' folder in the bundle, with their own manifest.</summary>
    public const string ExercisesFolder = "exercises";

    // Which build of the exercises is stored: their manifest's files, as a hash.
    private const string ExercisesBuildKey = "Exercises.Build";

    private Task? running;
    private Task? exercises;
    private IJSObjectReference? module;

    /// <summary>Pieces stored so far, out of how many, while it runs.</summary>
    public (int Done, int Total) Progress { get; private set; }

    public bool Running { get; private set; }

    /// <summary>The collection being added, by its file's name, while it's added; null while it's the bundle.</summary>
    public string? Adding { get; private set; }

    /// <summary>Pieces that couldn't be read, by title.</summary>
    public List<string> Skipped { get; } = [];

    public event Action? Changed;

    /// <summary>Starts preparing the bundled pieces that aren't in the Library yet; while it runs, a second call is the same run.</summary>
    public Task EnsureAsync() => running ??= Run();

    /// <summary>
    /// Stores the written exercises as their pieces, once a run of the app: those not here yet, or all of them again when the
    /// bundle's are another build of them (their music changed), and those it no longer has taken out. Whatever's been taken
    /// out of the Library they're stored: they aren't its pieces, and the Exercises list opens them.
    /// </summary>
    public Task EnsureExercisesAsync() => exercises ??= StoreExercises();

    private async Task StoreExercises()
    {
        if (await bundle.ReadAsync($"{ExercisesFolder}/manifest.json") is not { } bytes) return;
        LibraryManifest manifest;
        try
        {
            manifest = LibraryManifest.Read(Encoding.UTF8.GetString(bytes));
        }
        catch (System.Text.Json.JsonException)
        {
            return;
        }

        var entries = Entries(manifest).Where(e => e.Part is not null).ToList();
        var build = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(' ', manifest.Pieces.Select(p => $"{p.Id}:{p.Sha256}")))));
        var again = (await store.GetSettingsAsync()).GetValueOrDefault(ExercisesBuildKey) != build;
        var have = await store.GetPieceIdsAsync();
        var complete = true;
        await store.RefreshExercisesAsync([.. entries.Select(e => (e.Part!.Id, e.Part.Title, e.Piece))]);
        foreach (var (piece, part) in entries.Where(e => again || !have.Contains(e.Part!.Id)))
        {
            try
            {
                var gz = await bundle.ReadAsync($"{ExercisesFolder}/{part!.Mei}") ?? throw new InvalidOperationException($"{part.Mei} isn't in it.");
                await store.SavePieceAsync(RecordOf(piece, part, "exercise"), await Unzipped(gz), []);
            }
            catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException)
            {
                complete = false;
                Skipped.Add(part!.Title);
            }
        }
        // A failed replacement still has a row from the previous build. Retry it on the next launch.
        if (complete && again) await store.SetSettingAsync(ExercisesBuildKey, build);
    }

    // A piece as the Library keeps it, from its bundle's or collection's entry: a prepared one's part, or a PDF as it is.
    private static PieceRecord RecordOf(BundledPiece piece, PreparedPiece? part, string origin) =>
        new(part?.Id ?? piece.Id, origin, part?.Title ?? piece.Title, piece.Composer, piece.Work, part is null ? "pdf" : "mei", piece.File, piece.Midi,
            part?.Level ?? piece.Anchor, part?.TypicalLevel ?? piece.Anchor, part?.Reasons, part?.Bars ?? piece.Bars, piece.Source, piece.SourceUrl,
            piece.Licence, piece.LicenceUrl, piece.Credit, piece.Tier.ToString(), null, null, null, DateTimeOffset.Now, null);

    // A prepared piece's MEI, from its gzipped file, away from the screen's thread.
    private static Task<string> Unzipped(byte[] bytes) => Task.Run(() =>
    {
        using var reader = new StreamReader(new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress));
        return reader.ReadToEnd();
    });

    /// <summary>
    /// Puts Prima's own pieces back in the Library, every one, those removed by hand too: they're let in and stored again as on
    /// the first open, once anything being stored now is done.
    /// </summary>
    public Task PutBackAsync() => running = PutBack(running ?? Task.CompletedTask);

    private async Task PutBack(Task before)
    {
        // Whatever came of it: what was being stored says so itself.
        await Task.WhenAny(before);
        await store.PutOwnPiecesBackAsync();
        await Run();
    }

    private async Task Run()
    {
        // Prima's own taken out of the Library aren't put back by itself: none of them after Remove library, nor one removed by hand.
        var (allOut, removed) = await store.GetOwnPiecesOutAsync();
        if (allOut) return;

        var manifest = await bundle.ManifestAsync();
        if (manifest is null) return;

        var entries = Entries(manifest);
        if (entries.Count == 0) return;

        // A newer bundle's credits, titles and levels for PDFs reach pieces already here (their music and excerpts stay), and
        // bundled pieces it no longer has go: a collection that's now its separate pieces, say.
        var have = await store.GetPieceIdsAsync();
        await store.RefreshBundleAsync([.. entries.Select(e => (e.Part?.Id ?? e.Piece.Id, e.Part?.Title ?? e.Piece.Title, e.Piece))]);
        await KeepListings();

        var missing = entries.Where(e => (e.Part?.Id ?? e.Piece.Id) is var id && !have.Contains(id) && !removed.Contains(id)).ToList();
        if (missing.Count > 0) await StoreAll(missing, "bundle", bundle.ReadAsync, null);
    }

    // Where RCM's syllabus lists the bundle's pieces, from its file beside the manifest (Syllabus): each bundle brings them up to
    // date, before its pieces are stored, so the lists show them as the pieces come in. A file that can't be read leaves those
    // kept as they were.
    private async Task KeepListings()
    {
        if (await bundle.ReadAsync(Syllabus.RcmFile) is not { } bytes) return;
        try
        {
            var syllabus = Syllabus.Read(System.Text.Encoding.UTF8.GetString(bytes));
            await store.KeepListingsAsync("bundle", syllabus.Board, [.. syllabus.Listings]);
        }
        catch (System.Text.Json.JsonException)
        {
        }
    }

    // What a manifest holds, as the Library keeps it: a PDF as it is, a MusicXML piece as prepared (a collection as its pieces).
    private static List<(BundledPiece Piece, PreparedPiece? Part)> Entries(LibraryManifest manifest) =>
        [.. manifest.Pieces.SelectMany(p => p.Format == "pdf" ? [(Piece: p, Part: (PreparedPiece?)null)] : (p.Prepared ?? []).Select(x => (Piece: p, Part: (PreparedPiece?)x)))];

    // Stores pieces one at a time, with the progress shown: a prepared piece with its MEI and excerpts; a PDF as it is, or from a
    // collection copied in beside the imported files with its MIDI.
    private async Task StoreAll(List<(BundledPiece Piece, PreparedPiece? Part)> entries, string origin, Func<string, Task<byte[]?>> read, string? adding)
    {
        (Running, Adding, Progress) = (true, adding, (0, entries.Count));
        Changed?.Invoke();
        foreach (var (piece, part) in entries)
        {
            var id = part?.Id ?? piece.Id;
            var record = RecordOf(piece, part, origin);
            var saved = true;
            try
            {
                if (part is null && origin == "bundle") saved = await store.SavePieceAsync(record, null, []);
                else if (part is null)
                {
                    var pdf = await read(piece.File) ?? throw new InvalidOperationException($"{piece.File} isn't in it.");
                    var midi = piece.Midi is { } named ? await read(named) : null;
                    Directory.CreateDirectory(store.FilesPath);
                    await File.WriteAllBytesAsync(Path.Combine(store.FilesPath, id + ".pdf"), pdf);
                    if (midi is not null) await File.WriteAllBytesAsync(Path.Combine(store.FilesPath, id + ".mid"), midi);
                    await store.SavePieceAsync(record with { File = id + ".pdf", Midi = midi is null ? null : id + ".mid" }, null, []);
                }
                else
                {
                    var bytes = await read(part.Mei) ?? throw new InvalidOperationException($"{part.Mei} isn't in it.");
                    saved = await store.SavePieceAsync(record, await Unzipped(bytes), part.Excerpts);
                }
            }
            catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException)
            {
                Skipped.Add(record.Title);
            }
            // One of Prima's own isn't stored once they've all been taken out meanwhile (Remove library), nor will the rest be.
            if (!saved && origin == "bundle" && (await store.GetOwnPiecesOutAsync()).All) break;
            Progress = (Progress.Done + 1, Progress.Total);
            Changed?.Invoke();
        }
        (Running, Adding) = (false, null);
        Changed?.Invoke();
    }

    /// <summary>
    /// Imports the files the owner picked, one or several: MusicXML (.musicxml, .xml, .mxl), MEI or ABC as notation, MIDI written
    /// out as notation, PDFs as pages, and zips holding any of them. A PDF and the MIDI file of the same name are one piece: the
    /// PDF its pages, the MIDI its notes, to play along with and to be heard (the MIDI isn't a second piece). A collection from the Library
    /// tool (a zip with its manifest) is stored in the background with its progress shown; one built again first brings its pieces
    /// already here up to date and takes out the collection's pieces it no longer has. The piece to open when one came in, and a
    /// line about what came in and what couldn't.
    /// </summary>
    public async Task<(string? Id, string? Note)> ImportAsync(IReadOnlyList<(string Name, byte[] Data)> picked)
    {
        // A zip is opened up and its music taken like any file picked; anything else in it (a text file, a picture) is passed over.
        var files = new List<(string Name, byte[] Data)>();
        var notes = new List<string>();
        foreach (var (name, data) in picked)
        {
            if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                files.Add((name, data));
                continue;
            }

            ZipArchive zip;
            try
            {
                zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
            }
            catch (InvalidDataException)
            {
                notes.Add($"{name} isn't a zip that opens.");
                continue;
            }

            // The Library tool's collection: its manifest says what's in it.
            LibraryManifest? collection = null;
            if (zip.GetEntry("manifest.json") is { } manifest)
            {
                try
                {
                    await using var stream = manifest.Open();
                    collection = LibraryManifest.Read(await new StreamReader(stream).ReadToEndAsync());
                }
                catch (Exception e) when (e is InvalidDataException or System.Text.Json.JsonException)
                {
                }
            }
            if (collection is { Pieces.Count: > 0 })
            {
                // A collection built again: its pieces already here take its titles and credits, and once it names the whole of
                // itself (each of its zips does), the collection's pieces it no longer has go, whichever zip comes first.
                var entries = Entries(collection);
                var have = await store.GetPieceIdsAsync();
                var (changed, removed) = await store.RefreshCollectionAsync(
                    [.. entries.Where(e => have.Contains(e.Part?.Id ?? e.Piece.Id)).Select(e => (e.Part?.Id ?? e.Piece.Id, e.Part?.Title ?? e.Piece.Title, e.Piece))], collection.Collection);
                if (removed > 0) notes.Add($"{Pieces(removed)} the collection no longer has {(removed == 1 ? "was" : "were")} taken out.");
                if (changed > 0) notes.Add($"Titles and credits of {Pieces(changed)} brought up to date.");

                // Its pieces removed by hand stay out: importing the collection again doesn't bring them back.
                var removedByHand = await store.GetCollectionPiecesOutAsync();
                var keptOut = entries.Count(e => (e.Part?.Id ?? e.Piece.Id) is var id && !have.Contains(id) && removedByHand.Contains(id));
                if (keptOut > 0) notes.Add($"{Pieces(keptOut)} you removed {(keptOut == 1 ? "stays" : "stay")} out.");
                var adding = entries.Where(e => (e.Part?.Id ?? e.Piece.Id) is var id && !have.Contains(id) && !removedByHand.Contains(id)).ToList();
                if (adding.Count == 0)
                {
                    zip.Dispose();
                    notes.Add(keptOut > 0 ? $"Everything else in {name} is in the Library already." : $"Everything in {name} is in the Library already.");
                    continue;
                }

                // After the bundle's own run (started here if the Library hasn't been opened yet), so one thing is stored at a time.
                var before = EnsureAsync();
                running = AddCollection(before, zip, adding, name);
                continue;
            }

            using (zip)
            {
                var music = zip.Entries.Where(e => e.Name.Length > 0 && !e.Name.StartsWith('.') && !e.FullName.StartsWith("__MACOSX/", StringComparison.Ordinal)
                    && Path.GetExtension(e.Name).ToLowerInvariant() is ".mxl" or ".musicxml" or ".xml" or ".mei" or ".abc" or ".mid" or ".midi" or ".pdf").ToList();
                if (music.Count == 0) notes.Add($"{name} has no music in it that Prima reads.");
                foreach (var entry in music)
                {
                    await using var stream = entry.Open();
                    using var bytes = new MemoryStream();
                    await stream.CopyToAsync(bytes);
                    files.Add((entry.Name, bytes.ToArray()));
                }
            }
        }

        // A PDF's MIDI is the MIDI file of the same name beside it: "Numb.pdf" and "Numb.mid". They're one piece, so the MIDI
        // isn't taken by itself as well.
        var midiOf = files.Where(f => Path.GetExtension(f.Name).ToLowerInvariant() is ".mid" or ".midi")
            .GroupBy(f => Path.GetFileNameWithoutExtension(f.Name), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Data, StringComparer.OrdinalIgnoreCase);
        var paged = files.Where(f => Path.GetExtension(f.Name).Equals(".pdf", StringComparison.OrdinalIgnoreCase) && IsPdf(f.Data))
            .Select(f => Path.GetFileNameWithoutExtension(f.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var imported = new List<string>();
        foreach (var (name, data) in files)
        {
            var extension = Path.GetExtension(name).ToLowerInvariant();
            if (extension is ".mid" or ".midi" && paged.Contains(Path.GetFileNameWithoutExtension(name))) continue;

            var title = TitleFrom(name);
            var id = $"import-{Guid.NewGuid():N}";
            // Where it came from is the file as it was named: a PDF is kept under a name of Prima's own, and About says the real one.
            var record = new PieceRecord(id, "import", title, "", null, "mei", name, null, null, null, null, null, name, null, null, null, null, null, null, null, null, DateTimeOffset.Now, null);
            switch (extension)
            {
                case ".pdf":
                    if (!IsPdf(data))
                    {
                        notes.Add($"{name} isn't a PDF.");
                        continue;
                    }
                    var midi = midiOf.GetValueOrDefault(Path.GetFileNameWithoutExtension(name));
                    Directory.CreateDirectory(store.FilesPath);
                    await File.WriteAllBytesAsync(Path.Combine(store.FilesPath, id + ".pdf"), data);
                    if (midi is not null) await File.WriteAllBytesAsync(Path.Combine(store.FilesPath, id + ".mid"), midi);
                    var pages = record with { Format = "pdf", File = id + ".pdf", Midi = midi is null ? null : id + ".mid" };
                    // Its MIDI is its notes: written out, graded and cut as a MIDI file by itself is. One that can't be read
                    // leaves the piece its pages, and still plays it.
                    if (midi is not null && await NotesOf(pages, ".mid", midi) is var (mei, graded, cuts))
                    {
                        await store.SavePieceAsync(graded, mei, cuts);
                        imported.Add(id);
                        continue;
                    }
                    if (midi is not null)
                    {
                        // A MIDI that still plays is kept to be heard; one that's no MIDI at all isn't kept.
                        var plays = Plays(midi);
                        notes.Add($"{Path.GetFileNameWithoutExtension(name)}'s MIDI couldn't be read as music: it came in with its pages{(plays ? ", and can be heard" : " only")}.");
                        if (!plays)
                        {
                            File.Delete(Path.Combine(store.FilesPath, id + ".mid"));
                            pages = pages with { Midi = null };
                        }
                    }
                    await store.SavePieceAsync(pages, null, []);
                    imported.Add(id);
                    continue;
                case ".mxl" or ".musicxml" or ".xml" or ".mei" or ".abc" or ".mid" or ".midi":
                    (string Mei, PieceRecord Piece, IReadOnlyList<BundledExcerpt> Excerpts) music;
                    try
                    {
                        // A MIDI file has no notation of its own: the Core writes it out (MidiNotation says how), and it's read as MEI.
                        var written = extension is ".mid" or ".midi" ? await Task.Run(() => MidiNotation.Mei(data, title)) : null;
                        var bytes = written is null ? data : System.Text.Encoding.UTF8.GetBytes(written);
                        var (read, scored, excerpts) = await ReadMusic(bytes, written is null ? extension.TrimStart('.') : "mei", record);
                        var (fileTitle, composer) = Header(read);
                        music = (read, scored with { Title = fileTitle ?? title, Composer = composer ?? "" }, excerpts);
                    }
                    // Whatever a file trips on, in Verovio or in the Core, it's named and the rest still come in: a file from anywhere can
                    // hold what no list of errors foresees, as a drum part's notes without pitches once did, stopping the screen.
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        notes.Add($"{name} couldn't be read as music.");
                        continue;
                    }

                    await store.SavePieceAsync(music.Piece, music.Mei, music.Excerpts);
                    imported.Add(id);
                    continue;
                case ".mscz" or ".mscx":
                    notes.Add($"{name}: export it from MuseScore as MusicXML (File, Export), then import that.");
                    continue;
                case ".krn":
                    notes.Add($"{name}: Humdrum files need converting to MusicXML first (Verovio's own site does it).");
                    continue;
                default:
                    notes.Add($"{name}: Prima reads MusicXML, MEI, ABC, MIDI and PDF files, and zips of them, not {extension} ones.");
                    continue;
            }
        }

        if (imported.Count == 1 && notes.Count == 0) return (imported[0], null);
        var count = imported.Count switch { 0 => null, 1 => "1 piece imported.", _ => $"{imported.Count} pieces imported." };
        return (null, notes.Count == 0 && count is null ? null : string.Join(" ", new[] { count }.Concat(notes).OfType<string>()));
    }

    private static string Pieces(int count) => count == 1 ? "1 piece" : $"{count} pieces";

    private static bool Plays(byte[] midi)
    {
        try
        {
            return MidiFile.Read(midi).Notes.Count > 0;
        }
        catch (Exception e) when (e is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            return false;
        }
    }

    private static bool IsPdf(byte[] data) => data.Length >= 5 && data[0] == '%' && data[1] == 'P' && data[2] == 'D' && data[3] == 'F';

    /// <summary>
    /// A piece's title to begin with, from its file's name: without its extension, underscores as spaces, and without what a
    /// shop adds after the title ("Hallelujah - C Major - MN0258239" is Hallelujah). The owner can give it another.
    /// </summary>
    public static string TitleFrom(string file)
    {
        var title = Path.GetFileNameWithoutExtension(file).Replace('_', ' ');
        title = System.Text.RegularExpressions.Regex.Replace(title, @"(\s+-\s+[A-G](?:b|#|♭|♯|\s?flat|\s?sharp)?\s+(?:major|minor))?\s+-\s+MN\d+$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        title = System.Text.RegularExpressions.Regex.Replace(title, @"\s{2,}", " ").Trim();
        return title.Length > 0 ? title : Path.GetFileNameWithoutExtension(file);
    }

    // A file's notes for a piece: MIDI written out as notation, anything else read as it is; graded and cut. Null when the file
    // can't be read as music.
    private async Task<(string Mei, PieceRecord Graded, IReadOnlyList<BundledExcerpt> Excerpts)?> NotesOf(PieceRecord piece, string extension, byte[] data)
    {
        try
        {
            var written = extension is ".mid" or ".midi" ? await Task.Run(() => MidiNotation.Mei(data, piece.Title)) : null;
            return await ReadMusic(written is null ? data : System.Text.Encoding.UTF8.GetBytes(written), written is null ? extension.TrimStart('.') : "mei", piece);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Gives an uploaded piece its notes from a file of them (MIDI, MusicXML, MEI or ABC), in place of any it had: graded and cut
    /// like an import, to play along with. A PDF keeps its pages, a key away; a MIDI file is kept to be heard too. What to say
    /// when it can't be done; null when it's done.
    /// </summary>
    public async Task<string?> GiveNotesAsync(PieceRecord piece, string name, byte[] data)
    {
        var extension = Path.GetExtension(name).ToLowerInvariant();
        if (extension is not (".mid" or ".midi" or ".mxl" or ".musicxml" or ".xml" or ".mei" or ".abc")) return $"{name}: its notes come from a MIDI, MusicXML, MEI or ABC file.";
        if (await NotesOf(piece, extension, data) is not var (mei, graded, cuts)) return $"{name} couldn't be read as music.";

        if (extension is ".mid" or ".midi")
        {
            Directory.CreateDirectory(store.FilesPath);
            await File.WriteAllBytesAsync(Path.Combine(store.FilesPath, piece.Id + ".mid"), data);
            graded = graded with { Midi = piece.Id + ".mid" };
        }
        // A reading of its PDF kept before isn't where these notes are from.
        await store.DeleteReadingAsync(piece.Id);
        return await store.SavePieceAsync(graded, mei, cuts) ? null : "It's out of the Library.";
    }

    /// <summary>
    /// Gives an uploaded piece its pages, a PDF, in place of any it had: its notes stay, and its print is a key away. What to say
    /// when it can't be done; null when it's done.
    /// </summary>
    public async Task<string?> GivePagesAsync(PieceRecord piece, string name, byte[] data)
    {
        if (!IsPdf(data)) return $"{name} isn't a PDF.";

        Directory.CreateDirectory(store.FilesPath);
        await File.WriteAllBytesAsync(Path.Combine(store.FilesPath, piece.Id + ".pdf"), data);
        await store.SetPagesAsync(piece.Id, piece.Id + ".pdf");
        return null;
    }

    private async Task AddCollection(Task before, ZipArchive zip, List<(BundledPiece Piece, PreparedPiece? Part)> adding, string name)
    {
        await before;
        using (zip)
        {
            // An entry's bytes, read away from the screen's thread; one at a time, as the zip allows.
            await StoreAll(adding, "collection", path => Task.Run(() =>
            {
                if (zip.GetEntry(path) is not { } entry) return (byte[]?)null;
                using var stream = entry.Open();
                using var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                return bytes.ToArray();
            }), name);
        }
    }

    /// <summary>
    /// Keeps a PDF's notes as Claude read them (Transcription's MEI) as the piece's notation: graded and cut into excerpts like an
    /// import, its PDF and layout kept beside it for its print.
    /// </summary>
    public async Task KeepReadingAsync(PieceRecord piece, string mei)
    {
        var (prepared, graded, excerpts) = await ReadMusic(System.Text.Encoding.UTF8.GetBytes(mei), "mei", piece);
        await store.SavePieceAsync(graded, prepared, excerpts);
    }

    // Verovio makes the MEI; the Core reads it back, numbers its bars, cuts its excerpts and grades them, off the screen's thread.
    private async Task<(string Mei, PieceRecord Graded, IReadOnlyList<BundledExcerpt> Excerpts)> ReadMusic(byte[] bytes, string kind, PieceRecord record)
    {
        string raw;
        try
        {
            module ??= await js.InvokeAsync<IJSObjectReference>("import", "./_content/Prima.UI/Components/Sheet.razor.js");
            raw = await module.InvokeAsync<string?>("toMei", bytes, kind) ?? throw new FormatException("Verovio couldn't read it.");
        }
        catch (JSDisconnectedException)
        {
            module = null;
            throw;
        }
        return await Task.Run(() =>
        {
            var score = MeiReader.Read(raw);
            if (score.Expected().Count == 0) throw new FormatException("No notes.");

            var cuts = Excerpts.Cut(score);
            var (level, typical, reasons) = Excerpts.PieceGrade(score, cuts);
            var graded = record with { Level = level, TypicalLevel = typical, Reasons = reasons, Bars = score.Bars.Count(b => b.Number > 0) };
            return (MeiReader.Renumber(raw, score), graded, (IReadOnlyList<BundledExcerpt>)[.. cuts.Select(c => new BundledExcerpt(c.FirstBar, c.LastBar, c.Grade.Level, c.Grade.Within))]);
        });
    }

    // The title and composer the file gives, when it gives them: a title of only a number ("1", a movement's) isn't one.
    private static (string? Title, string? Composer) Header(string mei)
    {
        var head = System.Xml.Linq.XDocument.Parse(mei).Descendants().FirstOrDefault(e => e.Name.LocalName == "meiHead");
        string? Text(Func<System.Xml.Linq.XElement, bool> where) => head?.Descendants().Where(where).Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 1 && v.Any(char.IsLetter));
        var title = Text(e => e.Name.LocalName == "title");
        var composer = Text(e => e.Name.LocalName == "composer" || e.Name.LocalName == "persName" && (string?)e.Attribute("role") == "composer");
        return (title, composer);
    }
}
