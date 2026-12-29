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
    /// Only requests of one of these kinds.
    /// Two filters compare it by reference.
    /// </summary>
    public IReadOnlyCollection<RequestKind>? Kinds { get; init; }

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
    /// Whose requests these are: those of one of these API keys, <c>null</c> for all and an empty set for none.
    /// It is not a narrowing the reader chose, so <see cref="IsNarrowed"/> ignores it.
    /// Two filters compare it by reference.
    /// </summary>
    public IReadOnlyCollection<Guid>? KeyIds { get; init; }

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
    /// Whether anything but <see cref="Window"/> and <see cref="KeyIds"/> narrows the requests.
    /// </summary>
    public bool IsNarrowed => this with
    {
        Window = null,
        KeyIds = null
    } != new RequestFilter();
}
