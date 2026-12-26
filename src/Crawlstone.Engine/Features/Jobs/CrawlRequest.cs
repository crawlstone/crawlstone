using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Jobs.Crawling;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Scraping.Requests;
using FluentValidation;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// A crawl from one start address.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CrawlRequest : IJobRequest
{
    /// <summary>
    /// The address the crawl starts at.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// The most pages the crawl may have.
    /// </summary>
    public int Limit { get; init; } = 1_000;

    /// <summary>
    /// How many links from the start the crawl follows, <c>null</c> for no limit.
    /// </summary>
    public int? MaxDepth { get; init; }

    /// <summary>
    /// Regular expressions of which an address must match one; empty allows all.
    /// </summary>
    public IReadOnlyList<string> IncludePaths { get; init; } = [];

    /// <summary>
    /// Regular expressions of which an address must match none.
    /// </summary>
    public IReadOnlyList<string> ExcludePaths { get; init; } = [];

    /// <summary>
    /// Whether the patterns are matched against the whole address instead of its path.
    /// </summary>
    public bool MatchFullUrl { get; init; }

    /// <summary>
    /// How the site's sitemaps are used.
    /// </summary>
    public SitemapMode Sitemap { get; init; }

    /// <summary>
    /// Whether the crawl also takes pages of the site that are not below the start address.
    /// </summary>
    public bool EntireDomain { get; init; }

    /// <summary>
    /// Whether the crawl also takes pages on subdomains of the site.
    /// </summary>
    public bool Subdomains { get; init; }

    /// <summary>
    /// Whether the crawl also takes linked pages of other sites.
    /// </summary>
    public bool ExternalLinks { get; init; }

    /// <summary>
    /// Whether addresses that differ only in their query are the same page.
    /// </summary>
    public bool IgnoreQueryParameters { get; init; } = true;

    /// <summary>
    /// The rest between two pages in milliseconds; above 0 the crawl runs one page at a time.
    /// </summary>
    public int? DelayMs { get; init; }

    /// <summary>
    /// How many pages run at once, <c>null</c> for the configured default.
    /// </summary>
    public int? Concurrency { get; init; }

    /// <summary>
    /// How every page is scraped.
    /// </summary>
    public ScrapeOptions Scrape { get; init; } = new();

    /// <summary>
    /// Where the job reports to, <c>null</c> for no webhook.
    /// </summary>
    public JobWebhook? Webhook { get; init; }
}

/// <summary>
/// The rules of a crawl, of which a refusal names the first broken one.
/// The start address keeps to those of a scrape, which <see cref="JobStarter"/> checks last.
/// </summary>
public sealed class CrawlRequestValidator : AbstractValidator<CrawlRequest>
{
    public const int MaxPages = 10_000;

    private const int MaxDelayMs = 600_000;

    private static readonly string TooManyPatterns = $"There can be up to {PathPatterns.MostPatterns} patterns.";

    public CrawlRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Limit)
            .InclusiveBetween(1, MaxPages)
            .WithMessage("A crawl takes {From} to {To} pages.");

        RuleFor(request => request.MaxDepth)
            .GreaterThanOrEqualTo(0)
            .WithMessage("The depth can't be negative.");

        RuleFor(request => request.DelayMs)
            .InclusiveBetween(0, MaxDelayMs)
            .WithMessage("The delay must be between {From} and {To} milliseconds.");

        RuleFor(request => request.IncludePaths).Must(HaveRoom).WithMessage(TooManyPatterns);
        RuleForEach(request => request.IncludePaths).HasNoProblem(PathPatterns.ProblemOf);

        RuleFor(request => request.ExcludePaths).Must(HaveRoom).WithMessage(TooManyPatterns);
        RuleForEach(request => request.ExcludePaths).HasNoProblem(PathPatterns.ProblemOf);

        Include(new JobRequestValidator());
    }

    private static bool HaveRoom(IReadOnlyList<string> patterns) => patterns.Count <= PathPatterns.MostPatterns;
}
