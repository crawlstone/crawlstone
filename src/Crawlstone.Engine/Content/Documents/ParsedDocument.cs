using Crawlstone.Engine.Content.Results;

namespace Crawlstone.Engine.Content.Documents;

/// <summary>
/// A PDF or office document as simple HTML, which becomes markdown the way a web page does.
/// </summary>
/// <param name="Html">The content as HTML.</param>
/// <param name="Metadata">What the document says about itself.</param>
/// <param name="Warnings">Sentences for the caller about what was left out.</param>
public sealed record ParsedDocument(string Html, PageMetadata Metadata, IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// The HTML of each page by itself, in their order, <c>null</c> when nobody asked.
    /// </summary>
    public IReadOnlyList<string>? Pages { get; init; }
}
