namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatNewsHit : CompatPageHit
{
    // Firecrawl's name for a news hit's description
    public string? Snippet { get; init; }

    public string? Date { get; init; }

    public string? ImageUrl { get; init; }
}
