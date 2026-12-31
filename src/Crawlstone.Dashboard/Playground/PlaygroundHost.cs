using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Dashboard.Playground;

/// <summary>
/// What the playground has to know about the host it stands in.
/// </summary>
/// <param name="Api">The address below which the host's API answers, ending with a slash.</param>
public sealed record PlaygroundHost(Uri Api)
{
    /// <summary>
    /// Whether whoever uses the playground also runs the server.
    /// Else nothing is said about its configuration and its providers.
    /// </summary>
    public bool IsOwnServer { get; init; } = true;

    /// <summary>
    /// Whether the server keeps pages for later requests, or the options for that are left out.
    /// </summary>
    public bool HasCache { get; init; } = true;

    /// <summary>
    /// Whether pages can go through a proxy, or the options for that are left out.
    /// </summary>
    public bool HasProxies { get; init; } = true;

    /// <summary>
    /// Whether a language model answers for this person.
    /// </summary>
    public bool HasModel { get; init; }

    /// <summary>
    /// The page where a language model is set up, <c>null</c> where this person can't.
    /// </summary>
    public string? ModelSettings { get; init; }

    /// <summary>
    /// Where a failure can be mended, by its code, beside those the language model has.
    /// </summary>
    public IReadOnlyDictionary<ErrorCode, HostLink> Remedies { get; init; } = new Dictionary<ErrorCode, HostLink>();
}
