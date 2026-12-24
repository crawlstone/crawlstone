namespace Crawlstone.Engine.Features.Fetching;

/// <summary>What the actions of a request produced, each kind in the order of its actions.</summary>
public sealed record ActionResults
{
    public IReadOnlyList<CapturedImage> Screenshots { get; init; } = [];

    public IReadOnlyList<CapturedPage> Scrapes { get; init; } = [];

    public IReadOnlyList<ScriptOutput> Scripts { get; init; } = [];

    public IReadOnlyList<byte[]> Pdfs { get; init; } = [];
}
