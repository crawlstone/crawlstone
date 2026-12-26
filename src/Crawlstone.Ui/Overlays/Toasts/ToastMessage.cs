using Crawlstone.Ui.Primitives;

namespace Crawlstone.Ui.Overlays.Toasts;

/// <summary>
/// One toast on screen; hand it to <see cref="ToastService.Dismiss"/> to take it down before its time is up.
/// Two toasts with the same text are two messages.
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
