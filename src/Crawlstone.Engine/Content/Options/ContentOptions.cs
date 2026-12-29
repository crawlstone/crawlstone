using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Content.Options;

/// <summary>
/// What of a page is kept.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ContentOptions
{
    /// <summary>
    /// Whether only the main content is kept, without headers, menus and sidebars.
    /// </summary>
    public bool MainOnly { get; init; } = true;

    /// <summary>
    /// CSS selectors of the parts to keep, empty to choose none; any of them turns <see cref="MainOnly"/> off.
    /// </summary>
    public IReadOnlyList<string> Include { get; init; } = [];

    /// <summary>
    /// CSS selectors of the parts to leave out.
    /// </summary>
    public IReadOnlyList<string> Exclude { get; init; } = [];

    /// <summary>
    /// Whether inline image data is replaced by the alt text.
    /// </summary>
    public bool RemoveBase64Images { get; init; } = true;

    /// <summary>
    /// Whether the HTML keeps the image data that <see cref="RemoveBase64Images"/> takes out of the markdown.
    /// </summary>
    public bool Base64ImagesInHtml { get; init; }

    // A request says it at the format of that name
    /// <summary>
    /// What the markdown leaves out.
    /// </summary>
    [JsonIgnore]
    public MarkdownOptions Markdown { get; init; } = new();

    // A request says it in a part of its own, see `ScrapeOptions.Documents`
    /// <summary>
    /// How PDFs and office documents are read.
    /// </summary>
    [JsonIgnore]
    public DocumentOptions Documents { get; init; } = new();

    // A request says it in its format `attributes`
    /// <summary>
    /// The attributes to read.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<AttributeSelector> Attributes { get; init; } = [];
}
