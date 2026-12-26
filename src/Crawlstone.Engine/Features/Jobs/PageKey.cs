using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Builds the key that tells the pages of a job apart, of one length for the unique index.
/// </summary>
public static class PageKey
{
    /// <summary>
    /// Builds the key of an address.
    /// </summary>
    /// <param name="url">The address of the page.</param>
    /// <param name="ignoreQuery">
    /// Whether to leave the query out, so that <c>/list?page=1</c> and <c>/list?page=2</c> are one page.
    /// </param>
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
