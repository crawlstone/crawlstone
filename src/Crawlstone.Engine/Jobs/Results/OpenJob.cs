using System.Text.Json;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Results;

/// <summary>
/// A job that runs, with how many of its pages wait and how many are being worked on.
/// </summary>
/// <param name="Id">Unique identifier of the job.</param>
/// <param name="Kind">Whether the job is a crawl or a batch.</param>
/// <param name="Url">The address a crawl starts at, <c>null</c> for a batch.</param>
/// <param name="Request">The request as it may be shown, without its secrets.</param>
/// <param name="Waiting">The pages that wait for their turn within the job.</param>
/// <param name="Active">The pages that are on their way to a worker or being scraped.</param>
public sealed record OpenJob(
    Guid Id,
    JobKind Kind,
    Uri? Url,
    JsonElement Request,
    int Waiting,
    int Active
);
