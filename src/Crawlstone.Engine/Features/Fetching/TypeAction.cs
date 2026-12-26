using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Types text.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TypeAction : PageAction
{
    /// <summary>
    /// The text to type.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// CSS selector of the element to focus first, or <c>null</c>.
    /// </summary>
    public string? Selector { get; init; }
}
