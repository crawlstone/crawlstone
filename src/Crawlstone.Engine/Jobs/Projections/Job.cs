using System.Text.Json;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Projections;

/// <summary>
/// A crawl or batch as its events tell it.
/// While it runs, <see cref="JobProgress"/> counts its pages.
/// </summary>
public sealed record Job
{
    /// <summary>
    /// Unique identifier of the job, also the id of its event stream.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Whether the job is a crawl or a batch.
    /// </summary>
    public required JobKind Kind { get; init; }

    /// <summary>
    /// Whether the job runs, or how it ended.
    /// </summary>
    public JobStatus Status { get; init; }

    /// <summary>
    /// The address a crawl starts at, <c>null</c> for a batch.
    /// </summary>
    public Uri? Url { get; init; }

    /// <summary>
    /// The host of a crawl's start address or of a batch's first address, <c>null</c> for a batch without one.
    /// </summary>
    public string? Host { get; init; }

    /// <summary>
    /// The request as it may be shown, without its secrets.
    /// </summary>
    public required JsonElement Request { get; init; }

    /// <summary>
    /// The request with its secrets, encrypted; <see cref="Requests.JobRequests"/> reads it.
    /// </summary>
    public required string ProtectedRequest { get; init; }

    /// <summary>
    /// The API key that started the job, <c>null</c> when none did.
    /// </summary>
    public Guid? KeyId { get; init; }

    /// <summary>
    /// The API the job was started through.
    /// </summary>
    public JobFacade Facade { get; init; }

    /// <summary>
    /// What the caller was told about the start, such as an option Crawlstone doesn't have, <c>null</c> when nothing.
    /// </summary>
    public IReadOnlyList<string>? Warnings { get; init; }

    /// <summary>
    /// The name of the key as it was at the start, or of the dashboard member who started the job.
    /// </summary>
    public string? StartedBy { get; init; }

    /// <summary>
    /// When the job was started.
    /// </summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>
    /// When the job ended, <c>null</c> while it runs.
    /// </summary>
    public DateTimeOffset? FinishedAt { get; init; }

    /// <summary>
    /// From when on the pages and their results are deleted while the job stays, <c>null</c> while it runs.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>
    /// Why the job failed, <c>null</c> for any other job.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// The pages of the job without the skipped ones, set once it has ended.
    /// </summary>
    public int Total { get; init; }

    /// <summary>
    /// The pages that were scraped, set once the job has ended.
    /// </summary>
    public int Completed { get; init; }

    /// <summary>
    /// The pages that failed, set once the job has ended.
    /// </summary>
    public int Failed { get; init; }

    /// <summary>
    /// The completed pages that were read without the job's actions, set once the job has ended.
    /// </summary>
    public int WithoutActions { get; init; }
}
