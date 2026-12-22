namespace Flint.Features.Playground.Results;

/// <summary>Which addresses out of a fetched page may be a link in the dashboard.</summary>
internal static class WebAddress
{
    /// <summary>The address as a link, or null for one that is relative or would do more than open a page.</summary>
    public static string? LinkOf(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeMailto)
            ? url.AbsoluteUri
            : null;
}
