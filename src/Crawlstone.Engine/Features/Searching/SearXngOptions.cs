using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

public sealed class SearXngOptions
{
    [Setting("SearXNG address", "Where SearXNG answers, with JSON among its formats. Empty to do without it.")]
    public string BaseUrl { get; set; } = "http://searxng:8080";
}
