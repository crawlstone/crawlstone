using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Presses a key.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PressAction : PageAction
{
    /// <summary>
    /// Name of the key, such as <c>Enter</c>.
    /// </summary>
    public required string Key { get; init; }
}
