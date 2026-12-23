using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Foundations;

/// <summary>
/// The weboost mark at a size at or above the brand's minimum, with the brand's clear space (the red square's width)
/// on every side.
/// </summary>
public partial class Logo
{
    [Parameter]
    public LogoKind Kind { get; set; } = LogoKind.Wordmark;

    [Parameter]
    public LogoSize Size { get; set; } = LogoSize.Default;

    /// <summary>Hides the mark from assistive technology, for a logo inside a link or heading that names it.</summary>
    [Parameter]
    public bool Decorative { get; set; }

    private string ViewBox =>
        Kind switch
        {
            LogoKind.Icon => "0 0 64 64",
            LogoKind.Stacked => "0 0 360 356",
            _ => "0 0 460 100"
        };
}
