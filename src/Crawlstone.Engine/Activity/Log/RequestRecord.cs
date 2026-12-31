using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Activity.Log;

/// <summary>
/// One row of the request log, under the id its caller got as <c>X-Request-Id</c>.
/// </summary>
public sealed record RequestRecord
{
    /// <summary>
    /// The id of the request.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// What the caller asked for.
    /// </summary>
    public required RequestKind Kind { get; init; }

    /// <summary>
    /// When the request began, to the microsecond.
    /// </summary>
    public required DateTimeOffset At
    {
        get;
        // The log is paged by it
        init => field = value.InMicroseconds();
    }

    /// <summary>
    /// How long the request took, in milliseconds.
    /// </summary>
    public required long DurationMs { get; init; }

    /// <summary>
    /// How the request ended.
    /// </summary>
    public required RequestOutcome Outcome { get; init; }

    /// <summary>
    /// Whether it only started a job, whose pages have records of their own.
    /// </summary>
    public bool HasStartedJob { get; init; }

    /// <summary>
    /// Whether an API key, a dashboard user or a job asked.
    /// </summary>
    public required CallerKind CallerKind { get; init; }

    /// <summary>
    /// The id of the API key, <c>null</c> when no key asked.
    /// </summary>
    public Guid? KeyId { get; init; }

    /// <summary>
    /// The name of the caller.
    /// </summary>
    public required string CallerName { get; init; }

    /// <summary>
    /// The URL without user info and secrets, or the query of a search; <c>null</c> when it could not be read.
    /// </summary>
    public string? Target { get; init; }

    /// <summary>
    /// The host of the URL, <c>null</c> for a search and when the request could not be read.
    /// </summary>
    public string? Host { get; init; }

    /// <summary>
    /// The options as JSON without header values and typed text; <c>null</c> when unread or too large.
    /// </summary>
    public string? Options { get; init; }

    /// <summary>
    /// The code of the error catalog as the APIs write it, <c>null</c> without an error.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// The message of the error without secrets, <c>null</c> without an error.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// How the page was fetched, <c>null</c> when no fetch is known.
    /// </summary>
    public RequestFetch? Fetch { get; init; }

    /// <summary>
    /// What a language model read and wrote for it, <c>null</c> when none was counted.
    /// </summary>
    public ModelUsage? Tokens { get; init; }

    /// <summary>
    /// The bytes that went to and from proxies for it, <c>null</c> when none did.
    /// </summary>
    public long? ProxyBytes { get; init; }

    /// <summary>
    /// The warnings of a successful request, at most 20.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
