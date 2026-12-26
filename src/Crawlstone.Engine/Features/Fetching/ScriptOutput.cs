using System.Text.Json;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// The result of a caller's script.
/// </summary>
/// <param name="Type">
/// What JavaScript <c>typeof</c> says of the result, or the text <c>null</c> for a null result.
/// </param>
/// <param name="Value">The result as JSON, or <c>null</c> when there is none to pass on.</param>
public sealed record ScriptOutput(string Type, JsonElement? Value);
