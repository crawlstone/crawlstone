namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>
/// An address a crawl may take.
/// </summary>
/// <param name="Url">The address.</param>
/// <param name="Key">The <see cref="PageKey"/> that tells it from other pages.</param>
/// <param name="Depth">How many links lead from the start to the page, 0 for sitemap pages.</param>
public sealed record FoundPage(Uri Url, string Key, int Depth);
