using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Jobs.Crawls;

// What makes two addresses of a crawl the same page
internal static class CrawlAddress
{
    public static string KeyOf(Uri url, CrawlRequest request) =>
        PageKey.Of(PageAddress.Of(url), request.IgnoreQueryParameters);
}
