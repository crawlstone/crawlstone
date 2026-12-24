using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>A Cookie header as cookies of its host, the only form Chrome sends them in.</summary>
internal static class CallerCookies
{
    private const string Header = "Cookie";

    public static async Task AddAsync(IBrowserContext context, FetchRequest request)
    {
        var cookies = Parse(request).ToList();
        if (cookies.Count == 0) return;

        try
        {
            await context.AddCookiesAsync(cookies);
        }
        catch (PlaywrightException exception) when (context.Browser is { IsConnected: true })
        {
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.InvalidRequest, "The Cookie header holds a cookie Chrome refuses"),
                exception);
        }
    }

    /// <summary>The cookies the page would send to the address, as a header.</summary>
    public static async Task<string?> ReadAsync(IBrowserContext context, Uri url)
    {
        var cookies = await context.CookiesAsync([url.AbsoluteUri]);

        return cookies.Count == 0
            ? null
            : string.Join("; ", cookies.Select(cookie => $"{cookie.Name}={cookie.Value}"));
    }

    private static IEnumerable<Cookie> Parse(FetchRequest request) =>
        from header in request.Headers
        where header.Key.Equals(Header, StringComparison.OrdinalIgnoreCase)
        from pair in header.Value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        let parts = pair.Split('=', 2)
        where parts is [{ Length: > 0 }, _]
        select CreateCookie(parts[0].Trim(), parts[1].Trim(), request.Url);

    private static Cookie CreateCookie(string name, string value, Uri url) =>
        new()
        {
            Name = name,
            Value = value,
            Path = "/",
            Domain = url.IdnHost,
            Secure = url.Scheme == Uri.UriSchemeHttps
        };
}
