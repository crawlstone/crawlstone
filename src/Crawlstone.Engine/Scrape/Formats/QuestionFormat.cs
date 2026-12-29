using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks a language model a question about the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestionFormat : FormatRequest
{
    /// <summary>
    /// The question.
    /// </summary>
    public string Question { get; init; } = "";
}
