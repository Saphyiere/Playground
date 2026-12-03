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
using Prima.UI.Practice;

namespace Prima.UI.Tests;

/// <summary>
/// The written exercises are pieces (the owner, 3 December 2026: "exercises ARE pieces ... they should be identical"): stored from
/// their own folder of the bundle as the Library's pieces are, kept out of its lists and never taken out with it, and practised
/// on their own screens, which are practice mode with the exercise's own options in it.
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

    // Its piece opened by itself (a link from its history, say) is practised on the exercise's screen, with its options.
    [Fact]
    public async Task An_exercises_piece_opened_by_itself_goes_to_the_exercises_screen()
    {
        await using var host = new ComponentHost(new ExerciseBundle("exercise-five"));

        host.Context.Render<Piece>(p => p.Add(c => c.Id, "exercise-five"));

        Assert.EndsWith("/exercises/five", host.Context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    // The owner, 3 December 2026: "for exercises, we have exercises options on top of practice mode, but it should look blended
    // together". Its screen is practice mode (the piece's practice screen) with its card and its way on in the foot, and its key
    // is More's Key too; its piece is kept in the Library if it isn't there yet, for its runs and where it was left.
    [Fact]
    public async Task An_exercises_screen_is_practice_mode_with_its_own_options_and_its_key_is_Mores_Key()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));

        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));

        view.WaitForElement(".play-bar [data-piano=go]");
        Assert.Equal("exercise", (await host.Store.GetPieceAsync("exercise-five"))!.Origin);
        Assert.Equal("Five-finger patterns", view.Find(".page-head .page-kicker").TextContent);
        Assert.NotNull(view.Find(".play-foot .choice-card .choice-change"));
        Assert.NotNull(view.Find(".play-foot .bar-strip"));
        Assert.Equal("C major", view.Find(".play-foot .choice-card .exercise-key").TextContent);

        // A key chosen on the card's Change writes the music there, and More's Key says it.
        var rendered = host.Browser.Renders.Count;
        await Choosing.ChooseKey(view, "G major");
        view.WaitForAssertion(() => Assert.Equal("G major", view.Find(".play-foot .choice-card .exercise-key").TextContent));
        view.WaitForAssertion(() => Assert.True(host.Browser.Renders.Count > rendered));
        await view.InvokeAsync(() => view.Find(".change-panel .change-done").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        await view.InvokeAsync(() => view.Find("[data-action=more]").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        var more = view.WaitForElement(".play-more");
        Assert.Equal("G major", more.QuerySelector(".more-key .key-piano-name")!.TextContent);
        Assert.Equal("false", more.QuerySelector("[data-action=as-written]")!.GetAttribute("aria-pressed"));
        Assert.Equal((1, false), await host.Store.GetTrackAsync<ExerciseChoice>("exercise:five") is { } kept ? (kept.Fifths, kept.Minor) : default);
    }

    [Theory]
    [InlineData("five", "five", "exercises/five")]
    [InlineData("five", "hanon-01", "exercises/hanon-01")]
    [InlineData("drills", "notes", "drills/notes")]
    [InlineData("setup", "bench", "exercises/bench")]
    public async Task The_Exercises_list_opens_each_on_its_own_screen(string type, string exercise, string href)
    {
        await using var host = new ComponentHost();
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo($"exercises?type={type}");

        var list = host.Context.Render<ExerciseList>();

        list.WaitForElement($".ex-card[data-exercise={exercise}]");
        Assert.Equal(href, list.Find($".ex-card[data-exercise={exercise}]").GetAttribute("href"));
    }
}
