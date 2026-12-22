using System.Security.Cryptography;
using System.Text;
using Flint.Infrastructure.Urls;

namespace Flint.Features.Jobs;

/// <summary>What makes two addresses the same page of a job, at one length for the unique index.</summary>
public static class PageKey
{
    public static string Of(Uri url)
    {
        var key = Encoding.UTF8.GetBytes(UrlNormalizer.SamePageKey(url));

        return Convert.ToHexStringLower(SHA256.HashData(key));
    }
}
