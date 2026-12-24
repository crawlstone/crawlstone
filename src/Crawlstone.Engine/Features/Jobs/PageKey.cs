using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>What makes two addresses the same page of a job, at one length for the unique index.</summary>
public static class PageKey
{
    /// <summary>`ignoreQuery` makes `/list?page=1` and `/list?page=2` the same page.</summary>
    public static string Of(Uri url, bool ignoreQuery) => Of(ignoreQuery ? WithoutQuery(url) : url);

    public static string Of(Uri url)
    {
        var key = Encoding.UTF8.GetBytes(UrlNormalizer.SamePageKey(url));

        return Convert.ToHexStringLower(SHA256.HashData(key));
    }

    private static Uri WithoutQuery(Uri url)
    {
        var builder = new UriBuilder(url)
        {
            Query = ""
        };

        return builder.Uri;
    }
}
