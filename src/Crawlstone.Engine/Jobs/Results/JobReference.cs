using System.Text.Json;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Results;

/// <summary>
/// A job that was started or added to.
/// </summary>
/// <param name="Id">Unique identifier of the job.</param>
/// <param name="Kind">Whether the job is a crawl or a batch.</param>
/// <param name="Status">Whether the job runs, or how it ended.</param>
/// <param name="Url">The address a crawl starts at, <c>null</c> for a batch.</param>
/// <param name="InvalidUrls">The addresses of a batch that were left out because they cannot be scraped.</param>
public sealed record JobReference(
    Guid Id,
    JobKind Kind,
    JobStatus Status,
    Uri? Url,
    IReadOnlyList<string> InvalidUrls)
{
    // What an earlier start asked for, without its secrets, or null when this one made the job
    internal JsonElement? EarlierRequest { get; init; }
}
