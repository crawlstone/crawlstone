namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Settings of the SearXNG provider.
/// </summary>
public sealed class SearXngOptions
{
    /// <summary>
    /// Where SearXNG answers, with JSON among its formats.
    /// Empty does without it.
    /// </summary>
    public string BaseUrl { get; set; } = "http://searxng:8080";
}
