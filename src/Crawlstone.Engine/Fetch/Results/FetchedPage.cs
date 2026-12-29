using System.Text;

namespace Crawlstone.Engine.Fetch.Results;

/// <summary>
/// What one way of fetching a page, such as plain HTTP or a browser, brought back.
/// </summary>
/// <param name="RequestedUrl">The address that was asked for.</param>
/// <param name="FinalUrl">The address the page came from, after redirects.</param>
/// <param name="StatusCode">HTTP status of the answer.</param>
/// <param name="ContentType">The <c>Content-Type</c> header, or <c>null</c>.</param>
/// <param name="Headers">The response headers.</param>
/// <param name="Body">The bytes of the answer; for a rendered page the serialized DOM in UTF-8.</param>
/// <param name="DeclaredEncoding">The text encoding of <paramref name="Body"/> as declared, or <c>null</c>.</param>
/// <param name="IsRendered">Whether a browser rendered the page.</param>
/// <param name="Screenshot">The picture of the page, or <c>null</c> when there is none.</param>
/// <param name="Actions">What the actions produced, or <c>null</c>.</param>
public sealed record FetchedPage(
    Uri RequestedUrl,
    Uri FinalUrl,
    int StatusCode,
    string? ContentType,
    IReadOnlyDictionary<string, string> Headers,
    byte[] Body,
    Encoding? DeclaredEncoding,
    bool IsRendered,
    CapturedImage? Screenshot,
    ActionResults? Actions)
{
    /// <summary>
    /// What the caller should know about the page, such as a screenshot that was cut off.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// Why there is no picture of the part that was asked for, or <c>null</c>.
    /// </summary>
    public string? ScreenshotProblem { get; init; }

    /// <summary>
    /// Whether a rendered page was read before it was done, so content may be missing.
    /// </summary>
    public bool IsUnfinished { get; init; }
}
