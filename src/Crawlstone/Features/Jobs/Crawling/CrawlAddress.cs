using Crawlstone.Infrastructure.Urls;

namespace Crawlstone.Features.Jobs.Crawling;

/// <summary>What makes two addresses of a crawl the same page.</summary>
internal static class CrawlAddress
{
    public static string KeyOf(Uri url, CrawlRequest request) =>
        PageKey.Of(PageAddress.Of(url), request.IgnoreQueryParameters);
}
