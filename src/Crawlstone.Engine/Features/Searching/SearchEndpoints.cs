namespace Crawlstone.Engine.Features.Searching;

/// <summary>Where the hosted providers answer. Fixed: only a test points them elsewhere.</summary>
public sealed class SearchEndpoints
{
    public Uri Brave { get; set; } = new("https://api.search.brave.com/res/v1/");

    public Uri Serper { get; set; } = new("https://google.serper.dev/");
}
