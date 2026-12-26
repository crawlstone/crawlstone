using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Content;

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
    /// The most pages to read, up to <see cref="ContentLimitsOptions.MaxDocumentPages"/>, which <c>null</c> takes.
    /// </summary>
    public int? MaxPages { get; init; }
}
