using System.Text.Json;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Dashboard.Playground.Drafts;

namespace Crawlstone.Dashboard.Playground.Addresses;

internal static partial class DraftFields
{
    // The headers are no field: they can hold a password, and an address ends up in histories and logs
    public static IReadOnlyList<DraftField<ScrapeDraft>> Scrape { get; } =
    [
        new(
            "url", draft => AddressOf(draft.Url), (draft, text) => draft.Url = text, draft => draft.Url = ""),
        Choices<ScrapeDraft, ResultFormat>("formats", draft => draft.Formats, new ScrapeDraft().Formats),
        Switch<ScrapeDraft>("fullPage", draft => draft.FullPage, (draft, on) => draft.FullPage = on),
        Text<ScrapeDraft>("prompt", draft => draft.JsonPrompt, (draft, text) => draft.JsonPrompt = text),
        Text<ScrapeDraft>("schema", draft => draft.JsonSchema, (draft, text) => draft.JsonSchema = text),
        Option(Switch<ScrapeDraft>("mainOnly", draft => draft.MainOnly, (draft, on) => draft.MainOnly = on, true)),
        Option(Text<ScrapeDraft>("wait", draft => draft.WaitMs, (draft, text) => draft.WaitMs = text)),
        Option(Switch<ScrapeDraft>("mobile", draft => draft.Mobile, (draft, on) => draft.Mobile = on)),
        Option(Switch<ScrapeDraft>("fresh", draft => draft.Fresh, (draft, on) => draft.Fresh = on)),
        Option(Choice<ScrapeDraft, BrowserMode>("browser", draft => draft.Mode, (draft, mode) => draft.Mode = mode)),
        Option(Text<ScrapeDraft>("waitFor", draft => draft.WaitFor, (draft, text) => draft.WaitFor = text)),
        Option(Switch<ScrapeDraft>("blockAds", draft => draft.BlockAds, (draft, on) => draft.BlockAds = on, true)),
        Option(Choice<ScrapeDraft, ProxyUse>("proxy", draft => draft.Proxy, (draft, use) => draft.Proxy = use)),
        Option(Text<ScrapeDraft>("country", draft => draft.Country, (draft, text) => draft.Country = text)),
        Option(Text<ScrapeDraft>("languages", draft => draft.Languages, (draft, text) => draft.Languages = text)),
        Option(Text<ScrapeDraft>("include", draft => draft.Include, (draft, text) => draft.Include = text)),
        Option(Text<ScrapeDraft>("exclude", draft => draft.Exclude, (draft, text) => draft.Exclude = text)),
        Option(Text<ScrapeDraft>("timeout", draft => draft.TimeoutMs, (draft, text) => draft.TimeoutMs = text)),
        Option(Switch<ScrapeDraft>("skipTls", draft => draft.SkipTls, (draft, on) => draft.SkipTls = on)),
        Option(Switch<ScrapeDraft>(
            "documents", draft => draft.ParseDocuments, (draft, on) => draft.ParseDocuments = on, true)),
        Option(Text<ScrapeDraft>("maxPages", draft => draft.MaxPages, (draft, text) => draft.MaxPages = text)),
        Option(Switch<ScrapeDraft>("store", draft => draft.Store, (draft, on) => draft.Store = on, true)),
        Option(new DraftField<ScrapeDraft>("actions", WriteActions, ReadActions, draft => draft.Actions.Clear()))
    ];

    public static IReadOnlyList<DraftField<CrawlDraft>> Crawl { get; } =
    [
        .. Scrape.Select(OfCrawl),
        Text<CrawlDraft>("limit", draft => draft.Limit, (draft, text) => draft.Limit = text),
        Text<CrawlDraft>("depth", draft => draft.MaxDepth, (draft, text) => draft.MaxDepth = text),
        Text<CrawlDraft>("onlyPaths", draft => draft.IncludePaths, (draft, text) => draft.IncludePaths = text),
        Text<CrawlDraft>("withoutPaths", draft => draft.ExcludePaths, (draft, text) => draft.ExcludePaths = text)
    ];

    public static IReadOnlyList<DraftField<SearchDraft>> Search { get; } =
    [
        Text<SearchDraft>("q", draft => draft.Query, (draft, text) => draft.Query = text),
        Choices<SearchDraft, SearchSource>("sources", draft => draft.Sources, new SearchDraft().Sources),
        Option(Text<SearchDraft>("limit", draft => draft.Limit, (draft, text) => draft.Limit = text)),
        Option(new DraftField<SearchDraft>(
            "range", draft => DraftText.OrNull(draft.Range), ReadRange, draft => draft.Range = "")),
        Option(Text<SearchDraft>("from", draft => draft.From, (draft, text) => draft.From = text)),
        Option(Text<SearchDraft>("to", draft => draft.To, (draft, text) => draft.To = text)),
        Switch<SearchDraft>("pages", draft => draft.ReadPages, (draft, on) => draft.ReadPages = on),
        Option(Text<SearchDraft>("country", draft => draft.Country, (draft, text) => draft.Country = text)),
        Option(Text<SearchDraft>("language", draft => draft.Language, (draft, text) => draft.Language = text)),
        Option(Text<SearchDraft>(
            "only", draft => draft.IncludeDomains, (draft, text) => draft.IncludeDomains = text)),
        Option(Text<SearchDraft>(
            "without", draft => draft.ExcludeDomains, (draft, text) => draft.ExcludeDomains = text)),
        Option(Switch<SearchDraft>("safe", draft => draft.SafeSearch, (draft, on) => draft.SafeSearch = on)),
        Option(Text<SearchDraft>("timeout", draft => draft.TimeoutMs, (draft, text) => draft.TimeoutMs = text))
    ];

    // How many of the options differ from their default
    public static int CountSet(ScrapeDraft draft)
    {
        var set = Scrape.Count(field => field.IsOption && field.Write(draft) is not null);

        return string.IsNullOrWhiteSpace(draft.Headers)
            ? set
            : set + 1;
    }

    public static int CountSet(SearchDraft draft) =>
        Search.Count(field => field.IsOption && field.Write(draft) is not null);

    public static void ResetOptions(ScrapeDraft draft)
    {
        ResetOptions(draft, Scrape);
        draft.Headers = "";
    }

    public static void ResetOptions(SearchDraft draft) => ResetOptions(draft, Search);

    private static void ResetOptions<TDraft>(TDraft draft, IReadOnlyList<DraftField<TDraft>> fields)
    {
        foreach (var field in fields.Where(field => field.IsOption))
        {
            field.Reset(draft);
        }
    }

    // A crawl's draft is a scrape's with more
    private static DraftField<CrawlDraft> OfCrawl(DraftField<ScrapeDraft> field) =>
        new(field.Name, field.Write, field.Read, field.Reset, field.IsOption);

    private static DraftField<TDraft> Option<TDraft>(DraftField<TDraft> field) =>
        field with
        {
            IsOption = true
        };

    private static DraftField<TDraft> Text<TDraft>(
        string name, Func<TDraft, string> get, Action<TDraft, string> set) =>
        new(name, draft => DraftText.OrNull(get(draft)), set, draft => set(draft, ""));

    private static DraftField<TDraft> Switch<TDraft>(
        string name, Func<TDraft, bool> get, Action<TDraft, bool> set, bool isOn = false)
    {
        var changed = isOn ? "false" : "true";

        return new(
            name,
            draft => get(draft) == isOn ? null : changed,
            (draft, text) =>
            {
                if (bool.TryParse(text, out var on)) set(draft, on);
            },
            draft => set(draft, isOn));
    }

    private static DraftField<TDraft> Choice<TDraft, TValue>(
        string name, Func<TDraft, TValue> get, Action<TDraft, TValue> set)
        where TValue : struct, Enum =>
        new(
            name,
            draft => EqualityComparer<TValue>.Default.Equals(get(draft), default) ? null : NameOf(get(draft)),
            (draft, text) =>
            {
                if (Parse<TValue>(text) is { } value) set(draft, value);
            },
            draft => set(draft, default));

    private static DraftField<TDraft> Choices<TDraft, TValue>(
        string name, Func<TDraft, SortedSet<TValue>> get, SortedSet<TValue> standard)
        where TValue : struct, Enum
    {
        return new(
            name,
            draft => get(draft).SetEquals(standard) ? null : string.Join(',', get(draft).Select(NameOf)),
            (draft, text) =>
            {
                var chosen = text
                    .Split(',')
                    .Select(Parse<TValue>)
                    .OfType<TValue>()
                    .ToList();

                Choose(draft, chosen);
            },
            draft => Choose(draft, standard));

        void Choose(TDraft draft, IReadOnlyCollection<TValue> chosen)
        {
            get(draft).Clear();
            get(draft).UnionWith(chosen);
        }
    }

    // A name and a password in front of the host stay out of the address, as headers do
    private static string? AddressOf(string url) =>
        UserInfo().IsMatch(url)
            ? null
            : DraftText.OrNull(url);

    private static void ReadRange(SearchDraft draft, string text)
    {
        if (text == SearchDraft.CustomRange) draft.Range = text;
        else if (Parse<TimeRangePreset>(text) is { } preset) draft.Range = preset.ToString();
    }

    private static string? WriteActions(ScrapeDraft draft)
    {
        if (draft.Actions.Count == 0) return null;

        var actions = draft.Actions
            .Select(action => action.WithoutSecrets())
            .ToList();

        return JsonSerializer.Serialize(actions, CrawlstoneJson.Options);
    }

    private static void ReadActions(ScrapeDraft draft, string text)
    {
        try
        {
            var actions = JsonSerializer.Deserialize<List<PageAction?>>(text, CrawlstoneJson.Options) ?? [];
            var drafts = actions
                .OfType<PageAction>()
                .Select(ActionDraft.Of)
                .OfType<ActionDraft>();

            draft.Actions.AddRange(drafts);
        }
        catch (JsonException)
        {
            // Somebody else's text: the rest of the address still counts
        }
    }

    private static string NameOf<TValue>(TValue value) where TValue : struct, Enum =>
        JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    private static TValue? Parse<TValue>(string text) where TValue : struct, Enum =>
        Enum
            .GetValues<TValue>()
            .Where(value => value.ToString().Equals(text, StringComparison.OrdinalIgnoreCase))
            .Cast<TValue?>()
            .FirstOrDefault();

    // Also without a scheme: `name:password@host` is typed that way
    [GeneratedRegex(@"^\s*([a-z][a-z0-9+.-]*:)?(//)?[^/?#]*@", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserInfo();
}
