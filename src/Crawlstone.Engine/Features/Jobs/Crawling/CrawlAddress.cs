using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Features.Jobs.Crawling;

// What makes two addresses of a crawl the same page
internal static class CrawlAddress
{
    public static string KeyOf(Uri url, CrawlRequest request) =>
        PageKey.Of(PageAddress.Of(url), request.IgnoreQueryParameters);
}
