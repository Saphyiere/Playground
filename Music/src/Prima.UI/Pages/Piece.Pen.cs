using Prima.UI.Components;

namespace Prima.UI.Pages;

/// <summary>
/// The owner's marks on a notation piece's music, and pen mode for making them (wwwroot/pen.js and ink.js): writing with the pen
/// or a finger, a highlight over a stretch of bars, rubbing a mark out, Undo and Redo. The marks are the piece's own, kept in a
/// row of their own (PrimaStore.Marks), each pinned to its bar, staff or note, so they're drawn where they belong across or
/// upright, at any size and in another key; writing done in one key says which in another. They show whenever the music does,
/// while a run plays too (the owner, 28 November 2026: show them). Pen mode is the Pen key in the head (on the bar in full
/// screen): in it the bar under the music is the pen's (PenBar), and Done gives the bar back. A real pen held over the music
/// writes at once, and pen mode comes on with it.
/// </summary>
public partial class Piece
{
    private bool penOn, penUndo, penRedo;
    private string penTool = "pen", penBrush = "pencil", penTip = "fine", penColor = "yellow";

    // The sheet the marks were given to, and for which piece: a sheet drawn anew is given them again.
    private (Sheet Sheet, string Piece)? penSheet;

    // Pen mode is for a notation piece in Practice, its music on the screen and no run playing. (A PDF's pages come later.)
    private bool CanPen => piece is not null && !Pdf && !readingNotes && stage == Stage.Practice && score is not null && !playing;

    // Once the sheet is drawn: the piece's marks over its music, in the key it's drawn in.
    private async Task StartPen()
    {
        if (sheet is not { } on || piece is null || Pdf) return;
        if (penSheet is { } given && ReferenceEquals(given.Sheet, on) && given.Piece == piece.Id) return;
        penSheet = (on, piece.Id);
        var saved = await Store.GetMarksAsync(piece.Id);
        var names = Enumerable.Range(-7, 15).ToDictionary(f => f, f => (OwnKey with { Fifths = f }).Name);
        await on.StartPen(saved, KeyNow.Fifths, names);
        if (penOn) await UsePen();
    }

    // From the sheet's Painted, which doesn't wait.
    private void StartPenSoon() => _ = InvokeAsync(StartPen);

    private Task UsePen() => sheet?.UsePen(penOn ? penTool : null, penBrush, penTip, penColor) ?? Task.CompletedTask;

    // The Pen key: into pen mode, What's this put away (its taps on the music and the pen's can't share it), or out again.
    private async Task TogglePen()
    {
        if (penOn)
        {
            await LeavePen();
            return;
        }
        if (!CanPen) return;
        Unexplain();
        penOn = true;
        await UsePen();
    }

    // Done, a run starting, or the screen no longer for the pen: the bar is the run's again, the music the fingers'.
    private async Task LeavePen()
    {
        if (!penOn) return;
        penOn = false;
        await UsePen();
    }

    // A real pen wrote on the music before pen mode was on: it's on now, with the pen.
    private void PenStarted()
    {
        if (!CanPen) return;
        Unexplain();
        (penOn, penTool) = (true, "pen");
    }

    private Task PenSaved(string? marks) => piece is null ? Task.CompletedTask : Store.SaveMarksAsync(piece.Id, marks);

    private void PenHistoryChanged(PenHistory history) => (penUndo, penRedo) = (history.CanUndo, history.CanRedo);

    private Task ChoosePenTool(string tool)
    {
        penTool = tool;
        return UsePen();
    }

    private Task ChoosePenBrush(string brush)
    {
        penBrush = brush;
        return UsePen();
    }

    private Task ChoosePenTip(string tip)
    {
        penTip = tip;
        return UsePen();
    }

    private Task ChoosePenColor(string color)
    {
        penColor = color;
        return UsePen();
    }

    private Task PenUndo() => sheet?.PenUndo() ?? Task.CompletedTask;

    private Task PenRedo() => sheet?.PenRedo() ?? Task.CompletedTask;
}
