using System.Security.Cryptography;
using System.Text.Json;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Scrape.Cache;

// Everything that decides which page a request gets; requests with equal queries share a fetch
internal sealed record PageQuery
{
    // Older than any page is kept, and short of what a TimeSpan can hold
    private const long LongestAgeMs = 366L * 24 * 60 * 60 * 1_000;

    public required string CacheId { get; init; }

    // Without what the key leaves out, or one caller's tracking parameter would show in the page of another
    public required Uri Url { get; init; }

    public required BrowserMode Mode { get; init; }

    public required TimeSpan Wait { get; init; }

    public string? WaitSelector { get; init; }

    public required bool BlockAds { get; init; }

    public ScreenshotSpec? Screenshot { get; init; }

    // Such a request may get what another's fetch would refuse
    public bool TakesFiles { get; init; }

    public required ProxyUse Proxy { get; init; }

    // Zero reads nothing from the cache
    public required TimeSpan MaxAge { get; init; }

    // Set, the cache alone may answer
    public TimeSpan? MinAge { get; init; }

    public bool ReadsCache => MaxAge > TimeSpan.Zero || MinAge is not null;

    // Null for a request that brings headers, actions or a certificate nobody checks: its page is its caller's alone
    public static PageQuery? Of(ScrapeRequest request, PageCacheOptions options)
    {
        var (browser, transport) = (request.Browser, request.Request);
        var isOfItsCaller = transport.Headers.Count > 0 || transport.SkipTlsVerification || browser.Actions.Count > 0;
        if (isOfItsCaller) return null;

        var screenshot = request.ScreenshotSpec;
        var url = UrlNormalizer.Normalize(request.Url);

        return new PageQuery
        {
            CacheId = CacheIdOf(request, url),
            Url = new Uri(url),
            Mode = request.FetchMode,
            Wait = TimeSpan.FromMilliseconds(browser.WaitForMs),
            WaitSelector = browser.WaitForSelector,
            BlockAds = browser.BlockAds,
            Screenshot = screenshot,
            TakesFiles = request.TakesFiles,
            Proxy = transport.Proxy,
            MaxAge = options.Enabled && screenshot is null ? MaxAgeOf(request.Cache, options) : TimeSpan.Zero,
            MinAge = AgeOf(request.Cache.MinAgeMs)
        };
    }

    // Whether the page is young enough and was fetched at least the way this request asks for
    public bool IsSatisfiedBy(CachedPage page, DateTimeOffset now)
    {
        var age = now - page.FetchedAt;
        var isOfAge = MaxAge > TimeSpan.Zero && age <= MaxAge && (MinAge is null || age >= MinAge);

        return isOfAge && page.ExpiresAt > now && HasRightWay(page) && HasRightBrowser(page);
    }

    private bool HasRightWay(CachedPage page)
    {
        var isProxied = page.Rung is FetchRung.ProxyHttp or FetchRung.ProxyBrowser;

        return Proxy switch
        {
            ProxyUse.Always => isProxied,
            ProxyUse.Never => !isProxied,
            _ => true
        };
    }

    private bool HasRightBrowser(CachedPage page)
    {
        var isOfBrowser = page.Rung is FetchRung.Browser or FetchRung.ProxyBrowser;
        if (!isOfBrowser) return Mode is not BrowserMode.Always && Wait == TimeSpan.Zero && WaitSelector is null;

        return Mode is not BrowserMode.Never
            && page.BlocksAds == BlockAds
            && page.WaitedMs >= Wait.TotalMilliseconds
            && (WaitSelector is null || page.WaitedForSelector == WaitSelector);
    }

    private static TimeSpan MaxAgeOf(CacheOptions cache, PageCacheOptions options)
    {
        var longest = TimeSpan.FromDays(options.MaxAgeDays);
        var asked = AgeOf(cache.MaxAgeMs) ?? TimeSpan.FromHours(options.DefaultMaxAgeHours);

        return asked < longest
            ? asked
            : longest;
    }

    private static TimeSpan? AgeOf(long? milliseconds) =>
        milliseconds is { } age
            ? TimeSpan.FromMilliseconds(Math.Min(age, LongestAgeMs))
            : null;

    // As JSON, whose quotes keep one part from running into the next
    private static string CacheIdOf(ScrapeRequest request, string url)
    {
        var country = request.Request.Country?.ToLowerInvariant();
        var languages = request.Request.Languages.Select(language => language.ToLowerInvariant());
        var parts = JsonSerializer.SerializeToUtf8Bytes(new { url, request.Browser.Mobile, country, languages });
        var window = WindowOf(request);

        return Convert.ToHexStringLower(SHA256.HashData([.. parts, .. window]));
    }

    // Nothing for the usual one, so pages from before these options are still found
    private static byte[] WindowOf(ScrapeRequest request)
    {
        // A screenshot's own goes before, as in `ContextProfile`
        var viewport = request.ScreenshotSpec?.Viewport ?? request.Browser.Viewport;
        var (colors, frames) = (request.Browser.ColorScheme, request.Browser.IncludeFrames);
        var isUsual = viewport is null && colors is PageColors.Light && frames;

        return isUsual ? [] : JsonSerializer.SerializeToUtf8Bytes(new { viewport, colors, frames });
    }
}
