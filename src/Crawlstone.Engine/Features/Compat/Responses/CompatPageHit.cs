using System.Text.Json;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>A hit that is a page: once scraped, what `CompatDocument` holds stands next to its address.</summary>
public abstract record CompatPageHit
{
    public required string Url { get; init; }

    public required string Title { get; init; }

    public required int Position { get; init; }

    public string? Category { get; init; }

    public string? Markdown { get; init; }

    public string? Html { get; init; }

    public string? RawHtml { get; init; }

    public string? Summary { get; init; }

    public IReadOnlyList<string>? Links { get; init; }

    public IReadOnlyList<string>? Images { get; init; }

    public string? Screenshot { get; init; }

    public JsonElement? Json { get; init; }

    public IReadOnlyDictionary<string, object>? Metadata { get; init; }

    public string? Warning { get; init; }
}
