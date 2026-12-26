using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Indicators;

/// <summary>
/// A small dot in a state color, followed by the state's name or labelled with it, never color alone.
/// </summary>
public partial class StatusDot
{
    /// <summary>
    /// The state's name shown beside the dot.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public Tone Tone { get; set; } = Tone.Neutral;

    /// <summary>
    /// The state's name for screen readers, for a dot that stands without text.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// A ring that widens and fades, for a state that is live right now.
    /// </summary>
    [Parameter]
    public bool Pulse { get; set; }

    private bool HasText => ChildContent is not null;

    private bool IsLabelled => !HasText && !string.IsNullOrWhiteSpace(Label);

    private bool IsSilent => !HasText && !IsLabelled;
}
