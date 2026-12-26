using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// A page of a job as the native API shows it.
/// </summary>
public sealed record JobPageResult
{
    /// <summary>
    /// Unique identifier of the page.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// The address of the page.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// Where the page stands.
    /// </summary>
    public required JobPageState State { get; init; }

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
    /// How long the last try took, in milliseconds.
    /// </summary>
    public long? DurationMs { get; init; }

    /// <summary>
    /// When the last try ended, <c>null</c> before the first.
    /// </summary>
    public DateTimeOffset? FetchedAt { get; init; }

    /// <summary>
    /// Why the last try failed or the page was skipped, <c>null</c> otherwise.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// The code of <see cref="Error"/>.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// The scrape result, only for a page that has one and when the content was asked for.
    /// </summary>
    public ScrapeResult? Content { get; init; }
}
