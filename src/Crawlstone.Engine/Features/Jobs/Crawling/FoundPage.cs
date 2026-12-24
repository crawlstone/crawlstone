namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>An address a crawl may take, with the `PageKey` that tells it from others.</summary>
public sealed record FoundPage(Uri Url, string Key, int Depth);
