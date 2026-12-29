using System.Text.Json;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Search;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// From Firecrawl's options to those of the scraper, whose defaults hold for what was not sent
internal sealed class CompatOptionsMapper(CompatProxies proxies)
{
    public async Task<MappedOptions> MapAsync(
        CompatScrapeOptions sent, Uri site, CancellationToken cancellationToken)
    {
        var formats = NamedOption.ListOf("formats", sent.Formats);
        var actions = NamedOption.ListOf("actions", sent.Actions);
        var parsers = NamedOption.ListOf("parsers", sent.Parsers);
        var asked = CompatProxies.AskedFor(sent);

        var options = new ScrapeOptions
        {
            Formats = CompatFormats.Of(formats),
            Content = ContentOf(sent),
            Browser = BrowserOf(sent, CompatActions.Of(actions)),
            Request = RequestOf(sent, asked),
            Cache = CacheOf(sent),
            Documents = CompatParsers.Of(sent.Parsers is null ? null : parsers)
        };

        // Before any proxy is picked, so a request that is refused costs none
        ScrapeRequestRules.Check(options.For(site));
        var proxy = await proxies.ChooseAsync(sent, site, cancellationToken);
        var chosen = options with
        {
            Request = options.Request with { Proxy = proxy }
        };

        var warnings = UnsupportedOptions
            .WarningsOf(sent.Others)
            .Concat(RetentionWarningsOf(sent))
            .Concat(CompatProxies.WarningsOf(sent, proxy))
            .Concat(formats.Concat(actions).Concat(parsers).SelectMany(option => option.Warnings))
            .Distinct()
            .ToList();

        return new MappedOptions(chosen, warnings)
        {
            IsLockdown = sent.Lockdown is true
        };
    }

    private static IEnumerable<string> RetentionWarningsOf(CompatScrapeOptions sent)
    {
        if (sent.ZeroDataRetention is true)
            yield return "`zeroDataRetention` keeps the page out of the cache, but the request log keeps the URL.";

        if (sent.Lockdown is true)
            yield return "`lockdown` sends nothing to the site, but the request log keeps the URL.";
    }

    private static ContentOptions ContentOf(CompatScrapeOptions sent)
    {
        var defaults = new ContentOptions();

        return new ContentOptions
        {
            MainOnly = sent.OnlyMainContent ?? defaults.MainOnly,
            Include = sent.IncludeTags ?? defaults.Include,
            Exclude = sent.ExcludeTags ?? defaults.Exclude,
            RemoveBase64Images = sent.RemoveBase64Images ?? defaults.RemoveBase64Images,
            Base64ImagesInHtml = true
        };
    }

    private static BrowserOptions BrowserOf(CompatScrapeOptions sent, IReadOnlyList<PageAction> actions)
    {
        var defaults = new BrowserOptions();
        var options = new BrowserOptions
        {
            Mobile = sent.Mobile ?? defaults.Mobile,
            BlockAds = sent.BlockAds ?? defaults.BlockAds,
            Viewport = sent.Viewport,
            ColorScheme = sent.ColorScheme ?? defaults.ColorScheme,
            IncludeFrames = FramesOf(sent.IncludeFrames) ?? defaults.IncludeFrames,
            Actions = actions
        };

        return CompatWaits.Apply(options, sent.WaitFor);
    }

    // Crawlstone tells no frame with content from others, so `auto` is as good as `true`
    private static bool? FramesOf(JsonElement? sent) =>
        sent?.ToString().ToLowerInvariant() switch
        {
            null or "" => null,
            "auto" or "true" => true,
            "false" => false,
            _ => throw CompatRefusals.Of("includeFrames", "`includeFrames` must be `auto`, `true` or `false`.")
        };

    private static RequestOptions RequestOf(CompatScrapeOptions sent, ProxyUse proxy)
    {
        var defaults = new RequestOptions();

        return new RequestOptions
        {
            Headers = sent.Headers ?? defaults.Headers,
            TimeoutMs = sent.Timeout ?? defaults.TimeoutMs,
            SkipTlsVerification = sent.SkipTlsVerification ?? defaults.SkipTlsVerification,
            Proxy = proxy,
            Country = sent.Location?.Country,
            Languages = LanguagesOf(sent.Location) ?? defaults.Languages
        };
    }

    // Without languages Firecrawl takes those of the country
    private static IReadOnlyList<string>? LanguagesOf(CompatLocation? location)
    {
        if (location?.Languages is { Count: > 0 } languages) return languages;
        if (location?.Country is not { } country) return null;
        if (CountryLanguages.Of(country) is not var (language, _)) return null;

        return language.Contains('-', StringComparison.Ordinal)
            ? [language]
            : [$"{language}-{country.ToUpperInvariant()}", language];
    }

    private static CacheOptions CacheOf(CompatScrapeOptions sent)
    {
        var defaults = new CacheOptions();
        var minAge = sent.Lockdown is true
            ? sent.MinAge ?? 0
            : sent.MinAge;

        return new CacheOptions
        {
            // From the cache alone a page of any age will do, unless the caller says otherwise
            MaxAgeMs = sent.MaxAge ?? (minAge is null ? null : long.MaxValue),
            MinAgeMs = minAge,
            // A wish for privacy is never dropped in silence: nothing is cached
            Store = sent.ZeroDataRetention is not true && (sent.StoreInCache ?? defaults.Store)
        };
    }
}
