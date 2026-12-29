using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Fetch.Actions;

/// <summary>
/// Clicks an element.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClickAction : PageAction
{
    /// <summary>
    /// CSS selector of the element.
    /// </summary>
    public required string Selector { get; init; }

    /// <summary>
    /// Whether matching elements are clicked one after another, up to 100, not only the first.
    /// None that match is no failure then.
    /// </summary>
    public bool All { get; init; }
}
