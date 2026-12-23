using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One notification: a title, an optional one-line reason, an icon for its tone, an optional action and a dismiss
/// button. <see cref="ToastRegion"/> renders the ones <see cref="ToastService"/> puts up.
/// </summary>
public partial class Toast
{
    /// <summary>What happened, in at most 80 characters (ui-rules §4).</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>The reason or what to do next, in one line.</summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>The meaning, shown by an icon beside the title; Neutral and Signal show none.</summary>
    [Parameter]
    public Tone Tone { get; set; } = Tone.Neutral;

    /// <summary>The one action the toast offers; choosing it runs the action, then dismisses the toast.</summary>
    [Parameter]
    public ToastAction? Action { get; set; }

    [Parameter]
    public EventCallback OnDismiss { get; set; }

    // Sonner's icons per type, as shadcn/ui draws them in Lucide
    private IconName? ToneIcon =>
        Tone switch
        {
            Tone.Info => IconName.Info,
            Tone.Success => IconName.CircleCheck,
            Tone.Warning => IconName.TriangleExclamationPoint,
            Tone.Danger => IconName.CircleX,
            _ => null
        };

    private async Task RunActionAsync()
    {
        await Action!.Run();
        await OnDismiss.InvokeAsync();
    }

    private Task DismissAsync() => OnDismiss.InvokeAsync();
}
