using Flint.Infrastructure.Urls;

namespace Flint.Features.Jobs.Crawling;

/// <summary>How a crawl writes an address, and what makes two of them the same page.</summary>
internal static class CrawlAddress
{
    public static Uri Of(Uri url) => new(UrlNormalizer.Normalize(SessionIds.Without(url)));

    public static string KeyOf(Uri url, CrawlRequest request) => PageKey.Of(Of(url), request.IgnoreQueryParameters);
}
