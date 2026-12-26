namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// The page as it stood when a scrape action ran.
/// </summary>
/// <param name="Url">The address the page had then.</param>
/// <param name="Html">The page's HTML.</param>
public sealed record CapturedPage(Uri Url, string Html);
