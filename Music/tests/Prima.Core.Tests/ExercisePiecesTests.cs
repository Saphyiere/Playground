using System.Security.Cryptography;
using System.Text;
using Prima.Core.Generation;
using Prima.Core.Library;
using Prima.Core.Music;

namespace Prima.Core.Tests;

/// <summary>
/// The written exercises as the pieces they are (the owner, 3 December 2026: "exercises ARE pieces ... it should be a literal
/// musicXML file ... playing pieces and playing exercises should be THE EXACT SAME THING"): every exercise played from its music
/// is a piece with an id of its own, a score file in the library written at the tempo the exercise starts at.
/// </summary>
public class ExercisePiecesTests
{
    [Fact]
    public void Every_exercise_played_from_its_music_is_a_piece_with_an_id_of_its_own()
    {
        Assert.All(Exercises.All.Where(e => e.Kind == ExerciseKind.Played), e => Assert.NotNull(ExercisePieces.Find(ExercisePieces.IdOf(e)!)));
        Assert.Equal(ExercisePieces.All.Count, ExercisePieces.All.Select(p => p.Id).Distinct().Count());
        Assert.All(ExercisePieces.All, p => Assert.Same(p, ExercisePieces.Find(p.Id)));
        Assert.All(ExercisePieces.All, p => Assert.True(ExercisePieces.Is(p.Id)));

        // Read and do, or a drill made fresh each time: not a piece.
        Assert.Null(ExercisePieces.IdOf(Exercises.Find("bench")!));
        Assert.Null(ExercisePieces.IdOf(Exercises.Find("notes")!));
        Assert.Null(ExercisePieces.Find("exercise-bench"));
        Assert.False(ExercisePieces.Is("pdmx-QmZLmH4rC6AGdK4MYd4L7bhADET4o9wRSjoVWYJRoW6mrV"));

        // Hanon's studies by their numbers; a family's every variation, and a minor form where it's played in minor keys.
        Assert.Equal("exercise-hanon-01", ExercisePieces.IdOf(Hanon.All[0]));
        Assert.Equal(("Hanon No. 1 · The opening third", ExercisePieces.HanonComposer, ExercisePieces.HanonWork),
            ExercisePieces.Find("exercise-hanon-01") is { } first ? (first.Title, first.Composer, first.Work) : default);
        var bounce = Exercises.Find("bounce")!;
        Assert.Equal(ExerciseFamilies.Of("bounce")!.Every().Count(), ExercisePieces.All.Count(p => p.Exercise == bounce));
        Assert.All(ExercisePieces.All.Where(p => p.Exercise == bounce), p => Assert.Equal(bounce.Name, p.Work));
        var minor = ExercisePieces.Find("exercise-five-minor")!;
        Assert.Equal((new Key(0, true), "Five-finger pattern · minor"), (minor.Key, minor.Title));
        Assert.Null(ExercisePieces.Find("exercise-chromatic-minor"));
    }

    [Theory]
    [InlineData("exercise-five", 2)]
    [InlineData("exercise-waltz", 1)]
    [InlineData("exercise-hanon-05", 2)]
    [InlineData("exercise-bounce-interval-third-quick-1", 2)]
    public void Each_is_written_with_its_hands_parts_at_the_tempo_its_exercise_starts_at(string id, int staves)
    {
        var piece = ExercisePieces.Find(id)!;

        var score = MeiReader.Read(MeiWriter.Write(piece.Music(), piece.Exercise.Tempo));

        Assert.Equal(piece.Exercise.Tempo * score.Meter.BeatTicks / Ticks.Quarter, score.MainTempo());
        Assert.Equal(staves, score.Expected().Select(n => n.Staff).Distinct().Count());
    }

    // The library's exercises are written by the Library tool from here (dotnet run --project Music/tools/Prima.Library --
    // exercises): an exercise changed or added without running it again would open on the tablet as it was, or not at all.
    [Fact]
    public void The_librarys_exercises_are_these_pieces_as_their_music_is_written_now()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Directory.Build.props"))) root = root.Parent;
        var manifest = LibraryManifest.Read(File.ReadAllText(Path.Combine(root!.FullName, "Music", "library", "exercises", "manifest.json")));

        Assert.Equal(ExercisePieces.All.Select(p => (p.Id, p.Title, p.Work)), manifest.Pieces.Select(p => (p.Id, p.Title, p.Work)));
        var written = manifest.Pieces.ToDictionary(p => p.Id, p => p.Sha256);
        var changed = ExercisePieces.All.Where(p => Sha(MeiWriter.Write(p.Music(), p.Exercise.Tempo)) != written[p.Id]).Select(p => p.Id).ToList();
        Assert.Empty(changed);
        Assert.All(manifest.Pieces, p => Assert.Empty(p.Prepared![0].Excerpts));
    }

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
