namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// What the actions of a request produced, each kind in the order of its actions.
/// </summary>
public sealed record ActionResults
{
    /// <summary>
    /// The pictures of the <c>screenshot</c> actions.
    /// </summary>
    public IReadOnlyList<CapturedImage> Screenshots { get; init; } = [];

    /// <summary>
    /// The pages of the <c>scrape</c> actions.
    /// </summary>
    public IReadOnlyList<CapturedPage> Scrapes { get; init; } = [];

    /// <summary>
    /// The results of the <c>script</c> actions.
    /// </summary>
    public IReadOnlyList<ScriptOutput> Scripts { get; init; } = [];

    /// <summary>
    /// The files of the <c>pdf</c> actions.
    /// </summary>
    public IReadOnlyList<byte[]> Pdfs { get; init; } = [];
}
