namespace Crawlstone.Engine.Search.Providers;

/// <summary>
/// Where the hosted providers answer.
/// Fixed: only a test points them elsewhere.
/// </summary>
public sealed class SearchEndpoints
{
    /// <summary>
    /// The base address of the Brave search API.
    /// </summary>
    public Uri Brave { get; set; } = new("https://api.search.brave.com/res/v1/");

    /// <summary>
    /// The base address of the Serper search API.
    /// </summary>
    public Uri Serper { get; set; } = new("https://google.serper.dev/");

    /// <summary>
    /// The base address of the Litescrape API.
    /// </summary>
    public Uri Litescrape { get; set; } = new("https://api.litescrape.com/api/google/");
}
