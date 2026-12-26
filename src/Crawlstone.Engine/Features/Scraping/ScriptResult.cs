using System.Text.Json;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// What a script of an action returned.
/// </summary>
/// <param name="Type">What <c>typeof</c> says of the value, the text <c>"null"</c> for the value <c>null</c>.</param>
/// <param name="Value">The value as JSON, <c>null</c> when there is none, as for <c>undefined</c>.</param>
public sealed record ScriptResult(string Type, JsonElement? Value);
