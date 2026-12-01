using Dapper;

namespace Prima.UI.Storage;

public sealed partial class PrimaStore
{
    // The owner's marks on a piece's music: what the pen wrote, rings round notes and highlights, as the pen's layer keeps them
    // (wwwroot/pen.js, ink.js: each pinned to its bar, staff or note). One row a piece. A piece taken out of the Library keeps its
    // marks, so they're there again if it comes back (its file imported again, or the removal undone).
    private const string MarksSchema = """
        CREATE TABLE IF NOT EXISTS PieceMarks (
            Piece TEXT NOT NULL PRIMARY KEY,
            Marks TEXT NOT NULL,
            Changed TEXT NOT NULL
        );
        """;

    /// <summary>A piece's marks as the pen's layer saved them, or null for none.</summary>
    public Task<string?> GetMarksAsync(string piece) => RunAsync(c => c.QuerySingleOrDefaultAsync<string?>("SELECT Marks FROM PieceMarks WHERE Piece = @piece", new { piece }));

    /// <summary>Keeps a piece's marks, or forgets them when there are none left (null).</summary>
    public Task SaveMarksAsync(string piece, string? marks) => RunAsync(c => marks is null
        ? c.ExecuteAsync("DELETE FROM PieceMarks WHERE Piece = @piece", new { piece })
        : c.ExecuteAsync("INSERT INTO PieceMarks (Piece, Marks, Changed) VALUES (@piece, @marks, @changed) ON CONFLICT (Piece) DO UPDATE SET Marks = excluded.Marks, Changed = excluded.Changed",
            new { piece, marks, changed = Iso(DateTimeOffset.Now) }));
}
