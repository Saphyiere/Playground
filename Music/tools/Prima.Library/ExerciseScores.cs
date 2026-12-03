using System.Security.Cryptography;
using System.Text;
using Prima.Core.Generation;
using Prima.Core.Library;
using Prima.Core.Music;

namespace Prima.Library;

/// <summary>
/// The written exercises as score files, the pieces they are (<see cref="ExercisePieces"/>): each written out as MEI into
/// Music/library/exercises/pieces, then prepared as the bundle's other pieces are (Verovio engraves it, the Core numbers and
/// grades it), with that folder's own manifest. What's kept is the prepared file, as the app stores it: the MEI as written comes
/// from the exercises' own music again on any run, so it isn't. Their excerpts are left out, an exercise not being
/// sight-reading. The app keeps them as exercises (out of the Library's lists, never taken out with it) and opens them as pieces.
///
///   dotnet run --project Music/tools/Prima.Library -- exercises
/// </summary>
internal static class ExerciseScores
{
    public const string Name = "Prima";

    public static async Task Build(string root)
    {
        var output = Path.Combine(root, "Music", "library", "exercises");
        var folder = Path.Combine(output, "pieces");
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        Directory.CreateDirectory(folder);

        var written = new List<BundledPiece>();
        var notes = new Dictionary<string, IReadOnlyList<ExpectedNote>>();
        foreach (var piece in ExercisePieces.All)
        {
            var score = piece.Music();
            var mei = MeiWriter.Write(score, piece.Exercise.Tempo);
            var file = $"pieces/{piece.Id}.mei";
            await File.WriteAllTextAsync(Path.Combine(output, file), mei);
            var (source, sourceUrl, licence, licenceUrl, credit, tier) = Credits(piece.Exercise.HanonNumber);
            written.Add(new BundledPiece(piece.Id, piece.Title, piece.Composer, piece.Work, "mei", file, null, Sha(mei), source, sourceUrl, licence, licenceUrl, credit, tier,
                score.Bars.Count(b => b.Number > 0)));
            notes[piece.Id] = score.Expected();
        }

        var prepared = await Prepare.Run(written, root, output);
        prepared = [.. prepared.Select(p => p with { File = p.Prepared?[0].Mei ?? p.File, Prepared = [.. (p.Prepared ?? []).Select(x => x with { Excerpts = [] })] })];
        foreach (var raw in Directory.EnumerateFiles(folder, "*.mei")) File.Delete(raw);

        // Each as the app will have it, against what was written: the same notes, at the same times, in the same hands.
        var differ = 0;
        foreach (var piece in prepared)
        {
            var part = piece.Prepared![0];
            await using var gzip = new System.IO.Compression.GZipStream(File.OpenRead(Path.Combine(output, part.Mei)), System.IO.Compression.CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            var kept = MeiReader.Read(await reader.ReadToEndAsync()).Expected();
            static string Of(IEnumerable<ExpectedNote> n) => string.Join(' ', n.Select(x => $"{x.Tick}:{x.Midi}:{x.Length}:{x.Staff}").Order(StringComparer.Ordinal));
            if (Of(kept) == Of(notes[piece.Id])) continue;
            differ++;
            Console.WriteLine($"  {piece.Title} ({piece.Id}): its notes as prepared aren't the ones written.");
        }

        var missing = written.Select(w => w.Id).Except(prepared.Select(p => p.Id)).ToList();
        var manifest = new LibraryManifest(1, DateTime.UtcNow.ToString("yyyy-MM-dd"), prepared);
        await File.WriteAllTextAsync(Path.Combine(output, "manifest.json"), manifest.Write());
        Console.WriteLine($"{prepared.Count} exercises in {output}{(missing.Count > 0 ? $"; left out: {string.Join(", ", missing)}" : "")}.");
        if (differ > 0 || missing.Count > 0) Environment.ExitCode = 1;
    }

    // Who each is credited to, and on what terms: Hanon's studies as their edition says (HanonScores/README.md), Prima's own as its.
    private static (string Source, string SourceUrl, string Licence, string LicenceUrl, string Credit, Tier Tier) Credits(int? hanon) => hanon switch
    {
        int n when n <= 20 => ("RANOTE", $"https://ranote.zzxxccvv.com/en/s/hanon-{n:000}", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/",
            "C. L. Hanon, Schirmer edition, 1900. From the Mutopia edition by Steve Taylor and Javier Ruiz-Alma, adapted by RANOTE (ZZXXCCVV), re-engraved by Prima.", Tier.SA),
        int n when n <= 38 => ("RANOTE", $"https://ranote.zzxxccvv.com/en/s/hanon-{n:000}", "CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/",
            "C. L. Hanon, Schirmer edition, 1900. Score data entered by RANOTE (ZZXXCCVV), re-engraved by Prima, with fingering added from James Brigham's public-domain edition.", Tier.A),
        int n => ("RANOTE", $"https://ranote.zzxxccvv.com/en/s/hanon-{n:000}", "CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/",
            "C. L. Hanon, Schirmer edition, 1900. Score data entered by RANOTE (ZZXXCCVV), re-engraved by Prima.", Tier.A),
        null => (Name, "", "", "", "Written by Prima.", Tier.A),
    };

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
