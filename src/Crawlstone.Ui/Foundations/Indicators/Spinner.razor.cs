using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Indicators;

/// <summary>
/// An inline pending state: a turning circle in a status region that names what is loading.
/// </summary>
public partial class Spinner
{
    /// <summary>
    /// What is loading, read by screen readers; "Loading" when nothing more specific fits.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public IconSize? Size { get; set; }

    /// <summary>
    /// Hides the spinner from assistive technology, for a control that says it is busy itself.
    /// </summary>
    [Parameter]
    public bool Decorative { get; set; }
}
