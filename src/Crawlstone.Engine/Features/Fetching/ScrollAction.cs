using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Scrolls the page or an element.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrollAction : PageAction
{
    /// <summary>
    /// Which way to scroll.
    /// </summary>
    public ScrollDirection Direction { get; init; } = ScrollDirection.Down;

    /// <summary>
    /// How far; <c>null</c> means one <see cref="ScrollUnit.Viewport"/>.
    /// </summary>
    public ScrollAmount? Amount { get; init; }

    /// <summary>
    /// CSS selector of the element to scroll, or <c>null</c> for the page.
    /// </summary>
    public string? Selector { get; init; }
}
