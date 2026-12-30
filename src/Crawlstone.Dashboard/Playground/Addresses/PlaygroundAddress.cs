using Crawlstone.Dashboard.Playground.Drafts;
using Microsoft.AspNetCore.WebUtilities;

namespace Crawlstone.Dashboard.Playground.Addresses;

// What the page's address holds: the tab and what differs from the defaults, but no secrets
internal sealed record PlaygroundAddress(
    PlaygroundTab Tab, ScrapeDraft Scrape, SearchDraft Search, CrawlDraft Crawl)
{
    public const string Path = "playground";

    // Kestrel refuses a request line of more than 8 KB, so a longer address could not be loaded again
    private const int MaxLength = 6_000;

    private const string TabName = "tab";

    private const string SearchName = "search";

    private const string CrawlName = "crawl";

    // The address, without the drafts when they don't fit into one
    public string Write(out bool isComplete)
    {
        var (bare, fields) = Tab switch
        {
            PlaygroundTab.Search => ($"{Path}?{TabName}={SearchName}", FieldsOf(Search, DraftFields.Search)),
            PlaygroundTab.Crawl => ($"{Path}?{TabName}={CrawlName}", FieldsOf(Crawl, DraftFields.Crawl)),
            _ => (Path, FieldsOf(Scrape, DraftFields.Scrape))
        };

        var address = QueryHelpers.AddQueryString(bare, fields);
        isComplete = address.Length <= MaxLength;

        return isComplete
            ? address
            : bare;
    }

    public static PlaygroundAddress Read(Uri address)
    {
        var query = QueryHelpers.ParseQuery(address.Query);
        var scrape = new ScrapeDraft();
        var search = new SearchDraft();
        var crawl = new CrawlDraft();
        var tab = query.GetValueOrDefault(TabName).ToString() switch
        {
            SearchName => PlaygroundTab.Search,
            CrawlName => PlaygroundTab.Crawl,
            _ => PlaygroundTab.Scrape
        };

        if (tab is PlaygroundTab.Search) Fill(search, DraftFields.Search);
        else if (tab is PlaygroundTab.Crawl) Fill(crawl, DraftFields.Crawl);
        else Fill(scrape, DraftFields.Scrape);

        return new PlaygroundAddress(tab, scrape, search, crawl);

        void Fill<TDraft>(TDraft draft, IReadOnlyList<DraftField<TDraft>> fields)
        {
            foreach (var field in fields)
            {
                if (query.TryGetValue(field.Name, out var value) && value is [{ } text, ..]) field.Read(draft, text);
            }
        }
    }

    private static IEnumerable<KeyValuePair<string, string?>> FieldsOf<TDraft>(
        TDraft draft, IReadOnlyList<DraftField<TDraft>> fields) =>
        fields
            .Select(field => KeyValuePair.Create(field.Name, field.Write(draft)))
            .Where(field => field.Value is not null);
}
