using System.Text.Json;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>A scraped page as Firecrawl's clients read it; a format that was not asked for is left out.</summary>
public sealed record CompatDocument
{
    public string? Markdown { get; init; }

    public string? Html { get; init; }

    public string? RawHtml { get; init; }

    public string? Summary { get; init; }

    // Plain addresses: the SDK fails on objects
    public IReadOnlyList<string>? Links { get; init; }

    public IReadOnlyList<string>? Images { get; init; }

    public string? Screenshot { get; init; }

    public JsonElement? Json { get; init; }

    public CompatActionOutputs? Actions { get; init; }

    // Flat, whatever the page itself calls its meta tags
    public required IReadOnlyDictionary<string, object> Metadata { get; init; }

    public string? Warning { get; init; }
}
