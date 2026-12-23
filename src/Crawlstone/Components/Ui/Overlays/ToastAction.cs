namespace Crawlstone.Components.Ui.Overlays;

/// <summary>A toast's one action ("Undo"); choosing it runs <see cref="Run"/>, then dismisses the toast.</summary>
public sealed record ToastAction(string Text, Func<Task> Run);
