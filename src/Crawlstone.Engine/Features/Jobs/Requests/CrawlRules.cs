using Crawlstone.Engine.Features.Jobs.Crawling;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Scraping.Requests;

namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>What a crawl may ask for; the refusal names the field.</summary>
internal static class CrawlRules
{
    public const int MaxPages = 10_000;

    private const int MaxDelayMs = 600_000;

    public static void Check(CrawlRequest request)
    {
        if (request.Limit is < 1 or > MaxPages) throw JobRefusals.Of("limit", $"A crawl takes 1 to {MaxPages} pages.");
        if (request.MaxDepth < 0) throw JobRefusals.Of("maxDepth", "The depth can't be negative.");
        if (request.DelayMs is < 0 or > MaxDelayMs)
            throw JobRefusals.Of("delayMs", $"The delay must be between 0 and {MaxDelayMs} milliseconds.");

        Check("includePaths", request.IncludePaths);
        Check("excludePaths", request.ExcludePaths);
        JobRules.Check(request.Concurrency, request.Webhook, request.Scrape);

        // The rules of a single scrape, so a crawl starts wherever the scrape endpoint goes
        ScrapeRequestRules.Check(new ScrapeOptions().For(request.Url));
    }

    private static void Check(string field, IReadOnlyList<string> patterns)
    {
        if (patterns.Count > PathPatterns.MostPatterns)
            throw JobRefusals.Of(field, $"There can be up to {PathPatterns.MostPatterns} patterns.");

        foreach (var (index, pattern) in patterns.Index())
        {
            if (PathPatterns.ProblemOf(pattern) is { } problem) throw JobRefusals.Of($"{field}[{index}]", problem);
        }
    }
}
