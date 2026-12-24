using Crawlstone.Engine.Features;
using Crawlstone.Features.Playground.Drafts;
using Microsoft.AspNetCore.WebUtilities;

namespace Crawlstone.Features.Playground.Addresses;

/// <summary>What the page's address holds: the tab and what differs from the defaults, but no secrets.</summary>
internal sealed record PlaygroundAddress(PlaygroundTab Tab, ScrapeDraft Scrape, SearchDraft Search)
{
    public const string Path = "/playground";

    // Kestrel refuses a request line of more than 8 KB, so a longer address could not be loaded again
    private const int MaxLength = 6_000;

    private const string TabName = "tab";

    /// <summary>The address, without the drafts when they don't fit into one.</summary>
    public string Write(out bool isComplete)
    {
        var fields = Tab is PlaygroundTab.Search
            ? FieldsOf(Search, DraftFields.Search).Prepend(new(TabName, "search"))
            : FieldsOf(Scrape, DraftFields.Scrape);

        var address = QueryHelpers.AddQueryString(Path, fields);
        isComplete = address.Length <= MaxLength;

        return (isComplete, Tab) switch
        {
            (true, _) => address,
            (_, PlaygroundTab.Search) => $"{Path}?{TabName}=search",
            _ => Path
        };
    }

    public static PlaygroundAddress Read(Uri address)
    {
        var query = QueryHelpers.ParseQuery(address.Query);
        var scrape = new ScrapeDraft();
        var search = new SearchDraft();
        var tab = query.TryGetValue(TabName, out var name) && name == "search"
            ? PlaygroundTab.Search
            : PlaygroundTab.Scrape;

        if (tab is PlaygroundTab.Search) Fill(search, DraftFields.Search);
        else Fill(scrape, DraftFields.Scrape);

        return new PlaygroundAddress(tab, scrape, search);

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
