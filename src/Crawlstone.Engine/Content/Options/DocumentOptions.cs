using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Content.Options;

/// <summary>
/// Whether PDFs and office documents are parsed.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DocumentOptions
{
    /// <summary>
    /// Whether a document is read; one that is not fails the page.
    /// </summary>
    public bool Parse { get; init; } = true;

    /// <summary>
    /// Whether a document that is not read comes back in <c>rawBase64</c> instead of failing the page.
    /// </summary>
    public bool ReturnUnread { get; init; }

    /// <summary>
    /// The most pages to read, up to <see cref="ContentLimitsOptions.MaxDocumentPages"/>, which <c>null</c> takes.
    /// </summary>
    public int? MaxPages { get; init; }

    /// <summary>
    /// Whether the pages of a PDF come back one by one too.
    /// </summary>
    public bool Pages { get; init; }

    /// <summary>
    /// Whether the markdown of a PDF says where a page begins, by a rule and the comment <c>page 2</c>.
    /// </summary>
    public bool PageMarkers { get; init; }
}
