using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Waits for a time or for an element; exactly one of the two is set.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record WaitAction : PageAction
{
    /// <summary>
    /// How long to wait, or <c>null</c>.
    /// </summary>
    public int? Milliseconds { get; init; }

    /// <summary>
    /// CSS selector of the element to wait for, or <c>null</c>.
    /// </summary>
    public string? Selector { get; init; }
}
