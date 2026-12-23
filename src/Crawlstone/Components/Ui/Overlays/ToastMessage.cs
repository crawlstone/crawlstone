using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One toast <see cref="ToastService.Show"/> put up; hand it to <see cref="ToastService.Dismiss"/> to take it back
/// before its time is up. Each is a toast of its own, even with the same text as another.
/// </summary>
public sealed class ToastMessage
{
    internal ToastMessage(string title, string? description, Tone tone, ToastAction? action)
    {
        Title = title;
        Description = description;
        Tone = tone;
        Action = action;
    }

    public string Title { get; }

    public string? Description { get; }

    public Tone Tone { get; }

    public ToastAction? Action { get; }
}
