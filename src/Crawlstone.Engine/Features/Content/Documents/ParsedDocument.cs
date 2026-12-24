namespace Crawlstone.Engine.Features.Content.Documents;

/// <summary>A PDF or Word document as simple HTML, which becomes Markdown the way a web page does.</summary>
public sealed record ParsedDocument(string Html, PageMetadata Metadata, IReadOnlyList<string> Warnings);
