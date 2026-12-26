namespace Crawlstone.Ui.Overlays.Toasts;

/// <summary>
/// A toast's one action.
/// </summary>
/// <param name="Text">The action's label ("Undo").</param>
/// <param name="Run">Runs when the action is chosen, before the toast is dismissed.</param>
public sealed record ToastAction(string Text, Func<Task> Run);
