using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Runs a script of the caller's on the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScriptAction : PageAction
{
    /// <summary>
    /// The JavaScript to run.
    /// </summary>
    public required string Source { get; init; }
}
