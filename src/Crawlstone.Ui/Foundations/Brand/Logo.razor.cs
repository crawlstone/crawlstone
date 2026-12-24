using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Brand;

/// <summary>
/// The Crawlstone mark: Ember alone, or Ember above the lettering. Its sizes are whole multiples of the pixel grid, so
/// no pixel is ever blurred.
/// </summary>
public partial class Logo
{
    private const string Name = "Crawlstone";

    // The hand-drawn lettering, 176 by 25 pixels, as one path of rectangles
    private const string Letters =
        "M2 0h12v1h-12zM80 0h5v25h-5zM1 1h14v1h-14zM0 2h16v2h-16zM110 2h5v5h-5zM0 4h6v1h-6zM10 4h6v1h-6z"
        + "M0 5h5v15h-5zM11 5h5v3h-5zM20 7h11v4h-11zM35 7h12v1h-12zM53 7h5v13h-5zM71 7h5v13h-5zM91 7h12v1h-12z"
        + "M107 7h12v4h-12zM125 7h11v1h-11zM142 7h13v1h-13zM163 7h11v1h-11zM35 8h13v1h-13zM90 8h13v1h-13z"
        + "M124 8h13v1h-13zM142 8h14v1h-14zM162 8h13v1h-13zM35 9h14v2h-14zM89 9h14v2h-14zM123 9h15v2h-15z"
        + "M142 9h15v2h-15zM161 9h15v2h-15zM20 11h6v1h-6zM43 11h6v1h-6zM62 11h5v9h-5zM89 11h5v3h-5zM110 11h5v9h-5z"
        + "M123 11h6v1h-6zM132 11h6v1h-6zM142 11h6v1h-6zM151 11h6v1h-6zM161 11h5v3h-5zM171 11h5v3h-5z"
        + "M20 12h5v13h-5zM44 12h5v2h-5zM123 12h5v8h-5zM133 12h5v8h-5zM142 12h5v13h-5zM152 12h5v13h-5z"
        + "M36 14h13v1h-13zM89 14h12v1h-12zM161 14h15v4h-15zM35 15h14v1h-14zM89 15h13v1h-13zM34 16h15v2h-15z"
        + "M90 16h13v1h-13zM11 17h5v3h-5zM91 17h12v1h-12zM34 18h5v3h-5zM44 18h5v3h-5zM98 18h5v3h-5zM161 18h5v3h-5z"
        + "M0 20h6v1h-6zM10 20h6v1h-6zM53 20h6v1h-6zM61 20h7v1h-7zM70 20h6v1h-6zM110 20h6v1h-6zM123 20h6v1h-6z"
        + "M132 20h6v1h-6zM0 21h16v2h-16zM34 21h15v2h-15zM53 21h23v2h-23zM89 21h14v2h-14zM110 21h9v2h-9z"
        + "M123 21h15v2h-15zM161 21h15v2h-15zM1 23h14v1h-14zM35 23h14v1h-14zM54 23h21v1h-21zM89 23h13v1h-13z"
        + "M111 23h8v1h-8zM124 23h13v1h-13zM162 23h14v1h-14zM2 24h12v1h-12zM36 24h13v1h-13zM55 24h19v1h-19z"
        + "M89 24h12v1h-12zM112 24h7v1h-7zM125 24h11v1h-11zM163 24h13v1h-13z";

    [Parameter]
    public LogoKind Kind { get; set; } = LogoKind.Stacked;

    [Parameter]
    public LogoSize Size { get; set; } = LogoSize.Default;

    /// <summary>Hides the mark from assistive technology, for a logo inside a link or heading that names it.</summary>
    [Parameter]
    public bool Decorative { get; set; }

    private string IconSource =>
        Size switch
        {
            LogoSize.Small => "/_content/Crawlstone.Ui/brand/ember-16.svg",
            LogoSize.Large => "/_content/Crawlstone.Ui/brand/ember-64.svg",
            _ => "/_content/Crawlstone.Ui/brand/ember-32.svg"
        };
}
