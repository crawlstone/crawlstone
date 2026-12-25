namespace Crawlstone.Engine.Features.Searching;

public sealed class SearXngOptions
{
    // Where SearXNG answers, with JSON among its formats. Empty to do without it.
    public string BaseUrl { get; set; } = "http://searxng:8080";
}
