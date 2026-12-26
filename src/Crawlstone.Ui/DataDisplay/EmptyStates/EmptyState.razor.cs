using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.DataDisplay.EmptyStates;

/// <summary>
/// What a place without content says: one sentence and the one action that fills it.
/// </summary>
public partial class EmptyState
{
    /// <summary>
    /// One sentence that states the fact ("No letters sent yet.").
    /// </summary>
    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>
    /// The one action that changes it, usually a Button.
    /// </summary>
    [Parameter]
    public RenderFragment? Action { get; set; }

    /// <summary>
    /// A decorative icon above the sentence.
    /// </summary>
    [Parameter]
    public IconName? Icon { get; set; }
}
