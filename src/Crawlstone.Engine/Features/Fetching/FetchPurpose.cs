namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// What a fetch is for; only pages are checked against <c>robots.txt</c> and judged.
/// </summary>
public enum FetchPurpose
{
    Page,
    Robots,
    Sitemap
}
