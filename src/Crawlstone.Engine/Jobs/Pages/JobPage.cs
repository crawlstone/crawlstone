using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Pages;

/// <summary>
/// One address of a job, and how far it got.
/// The stored page holds the state; a message only carries the work.
/// </summary>
public sealed record JobPage
{
    /// <summary>
    /// Unique identifier of the page.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// The job the page belongs to.
    /// </summary>
    public required Guid JobId { get; init; }

    /// <summary>
    /// The position in order of discovery, from 1.
    /// </summary>
    public required int Ordinal { get; init; }

    /// <summary>
    /// The position among the completed pages, from 1 without gaps; <c>null</c> for a page that is not completed.
    /// </summary>
    public int? Place { get; init; }

    /// <summary>
    /// The address to scrape.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// What makes two addresses of a job the same page, see <see cref="PageKey"/>.
    /// </summary>
    public required string UrlKey { get; init; }

    /// <summary>
    /// The <see cref="PageKey"/> of the address the page led to, <c>null</c> unless a crawl saw it lead elsewhere.
    /// </summary>
    public string? FinalKey { get; init; }

    /// <summary>
    /// How many links lead from the start of a crawl to the page, 0 for the start, sitemap pages and batches.
    /// </summary>
    public int Depth { get; init; }

    /// <summary>
    /// Where the page stands.
    /// </summary>
    public JobPageState State { get; init; }

    /// <summary>
    /// How often the page was tried and failed.
    /// </summary>
    public int Attempts { get; init; }

    /// <summary>
    /// How often the page was begun without coming to an end since.
    /// </summary>
    public int Starts { get; init; }

    /// <summary>
    /// Whether the page's actions may have run, so that they are not run again.
    /// </summary>
    public bool MayHaveActed { get; init; }

    /// <summary>
    /// The HTTP status the site answered with, <c>null</c> without a result.
    /// </summary>
    public int? StatusCode { get; init; }

    /// <summary>
    /// The title of the fetched page, <c>null</c> without one.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The fetching step that brought the result, <c>null</c> without one.
    /// </summary>
    public FetchRung? Rung { get; init; }

    /// <summary>
    /// Whether the result came from the cache, so <see cref="Rung"/> tells how it once got there.
    /// </summary>
    public bool IsFromCache { get; init; }

    /// <summary>
    /// How long the last try took, in milliseconds.
    /// </summary>
    public long? DurationMs { get; init; }

    /// <summary>
    /// Why the last try failed or the page was skipped, <c>null</c> otherwise.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// The code of <see cref="Error"/> as the APIs write it.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// The blob token of the <c>ScrapeResult</c> as JSON, <c>null</c> without a result.
    /// </summary>
    public string? ResultBlob { get; init; }

    /// <summary>
    /// The blob tokens of the screenshots and PDFs of the result.
    /// </summary>
    public IReadOnlyList<string> Files { get; init; } = [];

    /// <summary>
    /// When the last try ended, <c>null</c> before the first.
    /// </summary>
    public DateTimeOffset? FetchedAt { get; init; }

    /// <summary>
    /// Whether the crawl starts here.
    /// </summary>
    public bool IsStartOf(Job job) => job.Kind is JobKind.Crawl && Ordinal == 1;
}
