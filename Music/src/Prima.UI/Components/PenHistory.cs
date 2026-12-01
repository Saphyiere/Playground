namespace Prima.UI.Components;

/// <summary>Whether the pen has a change to undo on the music, and one to redo.</summary>
public sealed record PenHistory(bool CanUndo, bool CanRedo);
