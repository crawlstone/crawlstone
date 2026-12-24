namespace Crawlstone.Engine.Features.Fetching;

/// <summary>The page as it stood when a scrape action ran.</summary>
public sealed record CapturedPage(Uri Url, string Html);
