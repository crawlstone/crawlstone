namespace Crawlstone.Engine.Features.Scraping;

/// <summary>What the actions of a request produced, in their order.</summary>
public sealed record ActionOutputs
{
    public IReadOnlyList<BlobLink> Screenshots { get; init; } = [];

    public IReadOnlyList<PageScrape> Scrapes { get; init; } = [];

    public IReadOnlyList<ScriptResult> Scripts { get; init; } = [];

    public IReadOnlyList<BlobLink> Pdfs { get; init; } = [];
}
