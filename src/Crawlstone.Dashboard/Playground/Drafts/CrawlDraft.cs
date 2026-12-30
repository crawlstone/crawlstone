using Crawlstone.Engine.Jobs.Requests;
using FluentValidation;

namespace Crawlstone.Dashboard.Playground.Drafts;

/// <summary>
/// A crawl as its fields stand on the page: where to start, which pages to take, and how each is scraped.
/// </summary>
public sealed class CrawlDraft : ScrapeDraft
{
    private static readonly string[] CrawlFields = ["limit", "maxDepth", "includePaths", "excludePaths"];

    /// <summary>
    /// The most pages to take, as typed, empty for the default.
    /// </summary>
    public string Limit { get; set; } = "";

    /// <summary>
    /// How many links from the start to follow, as typed, empty for no limit.
    /// </summary>
    public string MaxDepth { get; set; } = "";

    /// <summary>
    /// Regular expressions of which a path must match one, one per line, empty for all.
    /// </summary>
    public string IncludePaths { get; set; } = "";

    /// <summary>
    /// Regular expressions of which a path must match none, one per line.
    /// </summary>
    public string ExcludePaths { get; set; } = "";

    /// <summary>
    /// The request, only to be sent when the draft is valid: what can't be read is left at its default.
    /// </summary>
    public CrawlRequest ReadCrawl()
    {
        var standard = new CrawlRequest
        {
            Url = ReadUrl()
        };

        return standard with
        {
            Limit = DraftText.NumberOf(Limit) ?? standard.Limit,
            MaxDepth = DraftText.NumberOf(MaxDepth),
            IncludePaths = DraftText.LinesOf(IncludePaths),
            ExcludePaths = DraftText.LinesOf(ExcludePaths),
            Scrape = ReadOptions()
        };
    }

    public static new bool IsOption(string field) => !CrawlFields.Contains(field) && ScrapeDraft.IsOption(field);
}

internal sealed class CrawlDraftValidator : AbstractValidator<CrawlDraft>
{
    public CrawlDraftValidator()
    {
        Include(new ScrapeDraftValidator());

        RuleFor(draft => draft.Limit)
            .WholeNumber()
            .OverridePropertyName("limit");

        RuleFor(draft => draft.MaxDepth)
            .WholeNumber()
            .OverridePropertyName("maxDepth");
    }
}
