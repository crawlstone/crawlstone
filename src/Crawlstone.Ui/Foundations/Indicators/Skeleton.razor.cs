using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Indicators;

/// <summary>
/// A pulsing placeholder for content that is loading, hidden from assistive technology.
/// The region it sits in has to say that it is busy (<c>aria-busy="true"</c>).
/// </summary>
public partial class Skeleton
{
    [Parameter]
    public SkeletonShape Shape { get; set; } = SkeletonShape.Text;

    /// <summary>
    /// How many lines a text skeleton shows; the last of several is shorter, as a paragraph's is.
    /// </summary>
    [Parameter]
    public int Lines { get; set; } = 1;

    private int LineCount => Math.Max(1, Lines);
}
