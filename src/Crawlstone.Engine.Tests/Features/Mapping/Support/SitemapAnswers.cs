using System.Globalization;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Features.Mapping.Support;

public static class SitemapAnswers
{
    public static RequestDelegate Of(params IEnumerable<object> addresses)
    {
        var entries = addresses.Select(address => $"<url><loc>{Escaped(address)}</loc></url>");

        return Xml($"<urlset>{string.Concat(entries)}</urlset>");
    }

    public static RequestDelegate Index(params IEnumerable<object> files)
    {
        var entries = files.Select(file => $"<sitemap><loc>{Escaped(file)}</loc></sitemap>");

        return Xml($"<sitemapindex>{string.Concat(entries)}</sitemapindex>");
    }

    public static IEnumerable<object> Numbered(string prefix, int count) =>
        Enumerable
            .Range(1, count)
            .Select(number => prefix + number.ToString(CultureInfo.InvariantCulture));

    public static RequestDelegate Xml(string content) => SiteAnswers.Text(content, "application/xml");

    private static string Escaped(object address) =>
        $"{address}".Replace("&", "&amp;", StringComparison.Ordinal);
}
