using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>One address of a job. Its state is the truth, a message only carries the work.</summary>
public sealed record JobPage
{
    public required Guid Id { get; init; }

    public required Guid JobId { get; init; }

    // In order of discovery, from 1
    public required int Ordinal { get; init; }

    // Among the completed ones, from 1 without gaps in the order they came to it; null for every other page
    public int? Place { get; init; }

    public required Uri Url { get; init; }

    // What makes two addresses of a job the same page, see `PageKey`
    public required string UrlKey { get; init; }

    // The key of the address it led to, where that is another one
    public string? FinalKey { get; init; }

    // Links from the start of a crawl
    public int Depth { get; init; }

    public JobPageState State { get; init; }

    // How often it was tried and failed
    public int Attempts { get; init; }

    // How often it was begun without coming to any end since, see `PageStarts`
    public int Starts { get; init; }

    // Whether its actions may have run, which they must not twice, see `PageActions`
    public bool MayHaveActed { get; init; }

    public int? StatusCode { get; init; }

    public string? Title { get; init; }

    public FetchRung? Rung { get; init; }

    public long? DurationMs { get; init; }

    public string? Error { get; init; }

    // As the APIs write it
    public string? ErrorCode { get; init; }

    // The token of the `ScrapeResult` as JSON
    public string? ResultBlob { get; init; }

    // The tokens of its screenshots and PDFs
    public IReadOnlyList<string> Files { get; init; } = [];

    public DateTimeOffset? FetchedAt { get; init; }

    /// <summary>Whether the crawl starts here.</summary>
    public bool IsStartOf(Job job) => job.Kind is JobKind.Crawl && Ordinal == 1;
}
