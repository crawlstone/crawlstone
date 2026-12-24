using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Results;

/// <summary>Which addresses out of a fetched page may be a link in the dashboard.</summary>
internal static class WebAddress
{
    // Longer ones are no page, and reading one costs time for each place that names it
    private const int MaxLength = 4_096;

    /// <summary>The address as a link, or null for one that is relative or would do more than open a page.</summary>
    public static string? LinkOf(string? address) =>
        address is { Length: <= MaxLength }
        && Uri.TryCreate(address, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeMailto)
            ? url.AbsoluteUri
            : null;
}
