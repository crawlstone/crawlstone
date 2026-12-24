namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>What a page of a job brought. Its texts come from a fetched site and are shown as text alone.</summary>
public sealed record JobPageContent
{
    public required JobPageRow Page { get; init; }

    public string? Title { get; init; }

    public DateTimeOffset? FetchedAt { get; init; }

    public IReadOnlyList<PageText> Texts { get; init; } = [];

    // Of http and https only
    public IReadOnlyList<Uri> Links { get; init; } = [];

    public int LinkCount { get; init; }

    public IReadOnlyList<string> Screenshots { get; init; } = [];

    public IReadOnlyList<string> Pdfs { get; init; } = [];

    public IReadOnlyList<string> Warnings { get; init; } = [];

    // It was fetched, and the result can't be read anymore
    public bool IsContentGone { get; init; }
}
