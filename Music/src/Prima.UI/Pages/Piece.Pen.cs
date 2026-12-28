using Prima.UI.Components;

namespace Prima.UI.Pages;

/// <summary>
/// The owner's marks on a notation piece's music, and pen mode for making them (wwwroot/pen.js, pen-input.js and ink.js):
/// writing with the stylus or a finger, a highlight over a stretch of bars, rubbing a mark out, Undo and Redo. The marks are the
/// piece's own, kept in a row of their own (PrimaStore.Marks), each pinned to its bar, staff or note, so they're drawn where they
/// belong across or upright, at any size and in another key; writing done in one key says which in another. They show whenever
/// the music does, while a run plays too (the owner, 28 November 2026: show them). Pen mode is the Pen key in the head (on the
/// bar in full screen): in it the bar under the music is the pen's (PenBar), and Done gives the bar back. Nothing writes out of
/// pen mode, the stylus included (the owner, 30 November 2026). Stylus mode, on the pen's bar, has only the stylus write: a
/// finger scrolls the music and the hand holding the stylus does nothing. It comes on by itself once a stylus is seen on the
/// music or over it, and it's kept for every piece.
/// </summary>
public partial class Piece
{
    private const string StylusKey = "Pen.Stylus";

    private bool penOn, penUndo, penRedo, penStylus;
    private string penTool = "pen", penBrush = "pencil", penTip = "fine", penColor = "yellow";

    // The sheet the marks were given to, and for which piece: a sheet drawn anew is given them again.
    private (Sheet Sheet, string Piece)? penSheet;

    // Pen mode is for a notation piece in Practice, its music on the screen and no run playing. (A PDF's pages come later.)
    private bool CanPen => piece is not null && !Pdf && !readingNotes && stage == Stage.Practice && score is not null && !playing;

    // Once the sheet is drawn: the piece's marks over its music, in the key it's drawn in.
    private async Task StartPen()
    {
        if (sheet is not { } on || piece is null || Pdf) return;
        var id = inkId ?? piece.Id;
        if (penSheet is { } given && ReferenceEquals(given.Sheet, on) && given.Piece == id) return;
        penSheet = (on, id);
        var saved = await Store.GetMarksAsync(id);
        penStylus = (await Store.GetSettingsAsync()).GetValueOrDefault(StylusKey) == "on";
        var names = Enumerable.Range(-7, 15).ToDictionary(f => f, f => (OwnKey with { Fifths = f }).Name);
        await on.StartPen(saved, KeyNow.Fifths, names, penStylus);
        if (penOn) await UsePen();
    }

    // From the sheet's Painted, which doesn't wait.
    private void StartPenSoon() => _ = InvokeAsync(StartPen);

    private Task UsePen() => sheet?.UsePen(penOn ? penTool : null, penBrush, penTip, penColor, penStylus) ?? Task.CompletedTask;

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

    // Stylus mode, the pen's bar's Stylus: on, only the stylus writes; off, a finger writes too. Kept for every piece.
    private async Task ChooseStylus(bool on)
    {
        penStylus = on;
        await Store.SetSettingAsync(StylusKey, on ? "on" : null);
        await UsePen();
    }

    // The sheet saw a stylus, on the music or held over it, in pen mode or out of it: its layer has turned stylus mode on, and
    // it's kept. (Told again, in case a choice made meanwhile said it was off.)
    private async Task StylusSeen()
    {
        penStylus = true;
        await Store.SetSettingAsync(StylusKey, "on");
        await UsePen();
    }

    private string? inkId;
    private Task PenSaved(string? marks) => penSheet is { } drawn ? Store.SaveMarksAsync(drawn.Piece, marks) : Task.CompletedTask;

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
