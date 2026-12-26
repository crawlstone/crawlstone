namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// What a page of a job brought.
/// Its texts come from a fetched site: show them as text only.
/// </summary>
public sealed record JobPageContent
{
    /// <summary>
    /// The page's row.
    /// </summary>
    public required JobPageRow Page { get; init; }

    /// <summary>
    /// The title of the fetched page, cut where long; <c>null</c> without one.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// When the last try ended, <c>null</c> before the first.
    /// </summary>
    public DateTimeOffset? FetchedAt { get; init; }

    /// <summary>
    /// The formats of the result that are text.
    /// </summary>
    public IReadOnlyList<PageText> Texts { get; init; } = [];

    /// <summary>
    /// The http and https links of the page, without overlong ones and cut off where the list gets too long.
    /// </summary>
    public IReadOnlyList<Uri> Links { get; init; } = [];

    /// <summary>
    /// How many http and https links the page has.
    /// </summary>
    public int LinkCount { get; init; }

    /// <summary>
    /// The URLs of the screenshots.
    /// </summary>
    public IReadOnlyList<string> Screenshots { get; init; } = [];

    /// <summary>
    /// The URLs of the PDFs.
    /// </summary>
    public IReadOnlyList<string> Pdfs { get; init; } = [];

    /// <summary>
    /// The warnings of the scrape.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// Whether the page was completed but its result cannot be read anymore.
    /// </summary>
    public bool IsContentGone { get; init; }
}
