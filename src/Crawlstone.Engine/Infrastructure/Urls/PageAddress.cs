namespace Crawlstone.Engine.Infrastructure.Urls;

// How crawls and maps write an address: normalized, without the session a site puts into each link
internal static class PageAddress
{
    public static Uri Of(Uri url) => new(UrlNormalizer.Normalize(SessionIds.Without(url)));
}
