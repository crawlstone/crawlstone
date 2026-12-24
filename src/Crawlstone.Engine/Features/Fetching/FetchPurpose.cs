namespace Crawlstone.Engine.Features.Fetching;

/// <summary>What a fetch is for; robots.txt and the judge only look at pages.</summary>
public enum FetchPurpose
{
    Page,
    Robots,
    Sitemap
}
