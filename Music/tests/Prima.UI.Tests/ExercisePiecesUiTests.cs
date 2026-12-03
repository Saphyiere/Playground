using System.IO.Compression;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Library;
using Prima.Core.Music;
using Prima.UI.Host;
using Prima.UI.Library;
using Prima.UI.Pages;

namespace Prima.UI.Tests;

/// <summary>
/// The written exercises are pieces (the owner, 3 December 2026: "exercises ARE pieces ... they should be identical"): stored from
/// their own folder of the bundle as the Library's pieces are, kept out of its lists and never taken out with it, opened from
/// the Exercises on a piece's page, with the exercise's words and its other forms under About.
/// </summary>
public class ExercisePiecesUiTests
{
    // A bundle holding only these written exercises, as the Library tool writes them: their own folder and manifest.
    private sealed class ExerciseBundle : ILibraryBundle
    {
        private readonly Dictionary<string, byte[]> files = [];

        public ExerciseBundle(params string[] ids)
        {
            var pieces = new List<BundledPiece>();
            foreach (var id in ids)
            {
                var piece = ExercisePieces.Find(id)!;
                var mei = MeiWriter.Write(piece.Music(), piece.Exercise.Tempo);
                var file = $"pieces/{id}.mei.gz";
                using var buffer = new MemoryStream();
                using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, leaveOpen: true)) gzip.Write(Encoding.UTF8.GetBytes(mei));
                files[$"{LibraryPrep.ExercisesFolder}/{file}"] = buffer.ToArray();
                pieces.Add(new BundledPiece(id, piece.Title, piece.Composer, piece.Work, "mei", $"pieces/{id}.mei", null, id, "Prima", "", "", "", "Written by Prima.", Tier.A, 3,
                    Prepared: [new PreparedPiece(id, piece.Title, file, 2, 2, "", 3, [])]));
            }
            files[$"{LibraryPrep.ExercisesFolder}/manifest.json"] = Encoding.UTF8.GetBytes(new LibraryManifest(1, "test", pieces).Write());
        }

        public Task<LibraryManifest?> ManifestAsync() => Task.FromResult<LibraryManifest?>(null);

        public Task<byte[]?> ReadAsync(string path) => Task.FromResult(files.GetValueOrDefault(path));
    }

    [Fact]
    public async Task The_written_exercises_are_kept_as_pieces_out_of_the_Librarys_lists_and_Remove_library_leaves_them()
    {
        await using var host = new ComponentHost(new ExerciseBundle("exercise-five", "exercise-hanon-01"));
        await host.AddPiece();

        await host.Context.Services.GetRequiredService<LibraryPrep>().EnsureExercisesAsync();

        var five = await host.Store.GetPieceAsync("exercise-five");
        Assert.Equal(("exercise", "Five-finger pattern", "Prima", "Five-finger pattern"), (five!.Origin, five.Title, five.Composer, five.Work));
        Assert.NotNull(await host.Store.GetMeiAsync("exercise-five"));
        var view = host.Context.Render<Pages.Library>();
        // The one piece added, not the exercises.
        view.WaitForAssertion(() => Assert.Equal("1 piece · 1 uploaded", view.Find(".page-kicker").TextContent));

        await host.Store.RemoveLibraryAsync();

        Assert.Null(await host.Store.GetPieceAsync("test"));
        Assert.NotNull(await host.Store.GetPieceAsync("exercise-five"));
        Assert.NotNull(await host.Store.GetPieceAsync("exercise-hanon-01"));
    }

    [Fact]
    public async Task An_exercise_opens_as_its_piece_with_its_words_and_its_other_forms_under_About()
    {
        await using var host = new ComponentHost(new ExerciseBundle("exercise-five", "exercise-five-minor"));

        // Opened before the exercises were stored this run, as a tap on the list at once would: it waits for them.
        var view = host.Context.Render<Piece>(p => p.Add(c => c.Id, "exercise-five"));

        view.WaitForElement(".piece-about .exercise-steps");
        var about = view.Find(".piece-about");
        Assert.Contains("How to play", about.TextContent);
        Assert.Contains(Exercises.Find("five")!.Notice, about.TextContent);
        Assert.Equal(["library/exercise-five-minor"], view.FindAll(".piece-others a").Select(a => a.GetAttribute("href")));
        Assert.Equal("Five-finger pattern · minor", view.Find(".piece-others .piece-title").TextContent);
        // An exercise isn't the Library's to take out.
        Assert.DoesNotContain(view.FindAll("button"), b => b.TextContent.Contains("Remove from the Library", StringComparison.Ordinal));
        // Its practice is a piece's: Practice and Play through, and its history.
        Assert.Equal(["Practice", "Play through", "Practice history"], view.FindAll(".piece-actions .piece-key").Select(k => k.TextContent));
    }

    [Theory]
    [InlineData("five", "five", "library/exercise-five")]
    [InlineData("five", "hanon", "library/exercise-hanon")]
    [InlineData("drills", "notes", "drills/notes")]
    [InlineData("setup", "bench", "exercises/bench")]
    public async Task The_Exercises_list_opens_one_played_from_its_music_as_its_piece(string type, string exercise, string href)
    {
        await using var host = new ComponentHost();
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"exercises?type={type}");

        var list = host.Context.Render<ExerciseList>();

        list.WaitForElement($".ex-card[data-exercise={exercise}]");
        Assert.Equal(href, list.Find($".ex-card[data-exercise={exercise}]").GetAttribute("href"));
    }
}
