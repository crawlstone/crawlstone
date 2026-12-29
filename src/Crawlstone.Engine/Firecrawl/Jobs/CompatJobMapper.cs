using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// From Firecrawl's crawls and batches to Crawlstone's; the rules of a job stay with the job
internal sealed class CompatJobMapper(CompatOptionsMapper scraping)
{
    public const string ScrapeOptionsField = "scrapeOptions";

    private const int DefaultLimit = 10_000;

    private const string RetentionWarning =
        "Crawlstone keeps the pages of a job until it expires, also with `zeroDataRetention`.";

    private const string AppendWarning =
        "With `appendToId` the options and the webhook the batch was started with stay as they are.";

    private static readonly Uri AnyPage = new("https://example.org/");

    public async Task<MappedCrawl> MapAsync(CompatCrawlRequest sent, CancellationToken cancellationToken)
    {
        var defaults = new CrawlRequest
        {
            Url = CompatUrls.Of(sent.Url)
        };

        var asked = ScrapeOptionsOf(sent);

        // It reads the sitemap of the site in any case
        if (asked.Lockdown is true)
            throw CompatRefusals.Of(
                $"{ScrapeOptionsField}.lockdown", "A crawl visits the site, so it can't have `lockdown`.");

        var scrape = await CompatRefusals.Within(
            ScrapeOptionsField, () => scraping.MapAsync(asked, AnyPage, cancellationToken));

        var request = defaults with
        {
            Limit = sent.Limit ?? DefaultLimit,
            MaxDepth = sent.MaxDiscoveryDepth,
            IncludePaths = CompatPatterns.Of("includePaths", sent.IncludePaths ?? []),
            ExcludePaths = CompatPatterns.Of("excludePaths", sent.ExcludePaths ?? []),
            MatchFullUrl = sent.RegexOnFullURL ?? defaults.MatchFullUrl,
            Sitemap = sent.Sitemap ?? defaults.Sitemap,
            EntireDomain = sent.CrawlEntireDomain ?? defaults.EntireDomain,
            Subdomains = sent.AllowSubdomains ?? defaults.Subdomains,
            ExternalLinks = sent.AllowExternalLinks ?? defaults.ExternalLinks,
            IgnoreQueryParameters = sent.IgnoreQueryParameters ?? false,
            DelayMs = MillisecondsOf(sent.Delay),
            Concurrency = sent.MaxConcurrency,
            Scrape = scrape.Options,
            Webhook = CompatWebhooks.Of(sent.Webhook)
        };

        var warnings = UnsupportedOptions
            .WarningsOf(sent.Others)
            .Concat(scrape.Warnings)
            .Concat(RetentionWarningsOf(asked));

        return new MappedCrawl(request, [.. warnings.Distinct()]);
    }

    public async Task<MappedBatch> MapAsync(CompatBatchRequest sent, CancellationToken cancellationToken)
    {
        if (sent.Urls is null) throw CompatRefusals.Of("urls", "`urls` is required.");
        var appendTo = AppendToOf(sent.AppendToId);

        // Its pages are fetched as the running batch was told, which may visit the site
        if (appendTo is not null && sent.Lockdown is true)
            throw CompatRefusals.Of("lockdown", "`lockdown` can't be set for a batch that runs already.");

        var scrape = await CompatRefusals.Translated(() => scraping.MapAsync(sent, AnyPage, cancellationToken));
        var request = new BatchRequest
        {
            Urls = sent.Urls,
            IgnoreInvalidUrls = sent.IgnoreInvalidURLs ?? false,
            Concurrency = sent.MaxConcurrency,
            Scrape = scrape.Options,
            Webhook = CompatWebhooks.Of(sent.Webhook)
        };

        return new MappedBatch(request, appendTo, WarningsOf(appendTo, sent, scrape));
    }

    private static IReadOnlyList<string> WarningsOf(Guid? appendTo, CompatBatchRequest sent, MappedOptions scrape) =>
        appendTo is null
            ? [.. scrape.Warnings, .. RetentionWarningsOf(sent)]
            : [AppendWarning];

    private static Guid? AppendToOf(string? sent)
    {
        if (string.IsNullOrEmpty(sent)) return null;

        return Guid.TryParse(sent, out var id)
            ? id
            : throw CompatRefusals.Of("appendToId", "`appendToId` must be the id of a batch.");
    }

    private static CompatScrapeOptions ScrapeOptionsOf(CompatCrawlRequest sent)
    {
        var options = sent.ScrapeOptions is { ValueKind: not JsonValueKind.Null } json
            ? CompatJson.Read<CompatScrapeOptions>(json, ScrapeOptionsField)
            : new CompatScrapeOptions();

        return options with
        {
            ZeroDataRetention = sent.ZeroDataRetention is true || options.ZeroDataRetention is true
        };
    }

    // The job refuses what is out of range, so a number too large for it only has to stay too large
    private static int? MillisecondsOf(double? seconds) =>
        seconds switch
        {
            null => null,
            { } delay when !double.IsFinite(delay) => throw CompatJobRefusals.OfDelay(),
            { } delay => (int)Math.Clamp(Math.Ceiling(delay * 1_000), int.MinValue, int.MaxValue)
        };

    private static IEnumerable<string> RetentionWarningsOf(CompatScrapeOptions asked) =>
        asked.ZeroDataRetention is true
            ? [RetentionWarning]
            : [];
}
