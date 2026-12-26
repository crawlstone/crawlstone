using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scraping;

/// <summary>
/// Asks for a summary of the page by a language model.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SummaryFormat : FormatRequest;
