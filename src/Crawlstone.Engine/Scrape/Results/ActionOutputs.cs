using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Scrape.Files;

namespace Crawlstone.Engine.Scrape.Results;

/// <summary>
/// What the actions of a request produced, in their order.
/// </summary>
public sealed record ActionOutputs
{
    /// <summary>
    /// The screenshots the actions took.
    /// </summary>
    public IReadOnlyList<BlobLink> Screenshots { get; init; } = [];

    /// <summary>
    /// The pages the actions read.
    /// </summary>
    public IReadOnlyList<PageScrape> Scrapes { get; init; } = [];

    /// <summary>
    /// What the scripts of the actions returned.
    /// </summary>
    public IReadOnlyList<ScriptResult> Scripts { get; init; } = [];

    /// <summary>
    /// The PDFs the actions made.
    /// </summary>
    public IReadOnlyList<BlobLink> Pdfs { get; init; } = [];

    /// <summary>
    /// How each action went, also one that made nothing.
    /// </summary>
    public IReadOnlyList<ActionOutcome> Outcomes { get; init; } = [];
}
