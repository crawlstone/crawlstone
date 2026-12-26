using Crawlstone.Engine.Activity.Log;

namespace Crawlstone.Engine.Activity.Queries;

/// <summary>
/// Which requests the log page shows; a property that is <c>null</c> or <c>false</c> narrows nothing.
/// </summary>
public sealed record RequestFilter
{
    /// <summary>
    /// Only requests of this kind.
    /// </summary>
    public RequestKind? Kind { get; init; }

    /// <summary>
    /// Only requests that ended this way.
    /// </summary>
    public RequestOutcome? Outcome { get; init; }

    /// <summary>
    /// Only requests to exactly this host, in any case.
    /// </summary>
    public string? Host { get; init; }

    /// <summary>
    /// Whether only requests without a host are shown, as searches are.
    /// </summary>
    public bool WithoutHost { get; init; }

    /// <summary>
    /// Only requests of the API key with this id.
    /// </summary>
    public Guid? KeyId { get; init; }

    /// <summary>
    /// Only requests that failed with this code of the error catalog.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// The start of a host, of a URL with or without its scheme, or of the query of a search.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Only requests that began at most this long ago.
    /// </summary>
    public TimeSpan? Window { get; init; }

    // A time range is a view, not a narrowing: without the others it can still be empty only because nothing ran
    /// <summary>
    /// Whether anything but <see cref="Window"/> narrows the requests.
    /// </summary>
    public bool IsNarrowed => this with
    {
        Window = null
    } != new RequestFilter();
}
