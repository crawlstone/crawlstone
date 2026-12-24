namespace Crawlstone.Engine.Features.Activity;

/// <summary>Which requests the log page shows; a part left null doesn't narrow.</summary>
public sealed record RequestFilter
{
    public RequestKind? Kind { get; init; }

    public RequestOutcome? Outcome { get; init; }

    public string? Host { get; init; }

    // Only those without a host, as searches are
    public bool WithoutHost { get; init; }

    public Guid? KeyId { get; init; }

    public string? ErrorCode { get; init; }

    // The start of a URL or of a host
    public string? Search { get; init; }

    public TimeSpan? Window { get; init; }

    // A time range is a view, not a narrowing: without the others it can still be empty only because nothing ran
    public bool IsNarrowed => this with
    {
        Window = null
    } != new RequestFilter();
}
