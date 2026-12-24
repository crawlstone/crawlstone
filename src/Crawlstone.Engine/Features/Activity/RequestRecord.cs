using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Persistence;

namespace Crawlstone.Engine.Features.Activity;

/// <summary>One row of the request log, under the id its caller got as `X-Request-Id`.</summary>
public sealed record RequestRecord
{
    public required Guid Id { get; init; }

    public required RequestKind Kind { get; init; }

    // The log is paged by it
    public required DateTimeOffset At
    {
        get;
        init => field = value.InMicroseconds();
    }

    public required long DurationMs { get; init; }

    public required RequestOutcome Outcome { get; init; }

    public required CallerKind CallerKind { get; init; }

    public Guid? KeyId { get; init; }

    public required string CallerName { get; init; }

    // The URL without user info and secrets, or the query of a search; null when the request couldn't be read
    public string? Target { get; init; }

    public string? Host { get; init; }

    // The request's options as JSON, without header values and typed text
    public string? Options { get; init; }

    // The code of the error catalog as the APIs write it
    public string? ErrorCode { get; init; }

    public string? ErrorMessage { get; init; }

    public RequestFetch? Fetch { get; init; }

    // What a language model read and wrote for it; null when it counted nothing
    public ModelUsage? Tokens { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
