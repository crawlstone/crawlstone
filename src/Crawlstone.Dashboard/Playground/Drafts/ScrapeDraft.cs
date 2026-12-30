using System.Text.Json;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Dashboard.Playground.Drafts;

/// <summary>
/// A scrape as its fields stand on the page; a new one asks for what the API does by default.
/// </summary>
public class ScrapeDraft
{
    /// <summary>
    /// The field name for problems with the JSON prompt, which the API knows only as part of a format.
    /// </summary>
    public const string PromptField = "json.prompt";

    /// <summary>
    /// The field name for problems with the JSON schema.
    /// </summary>
    public const string SchemaField = "json.schema";

    private const string AnyAddress = "https://example.com";

    // The fields that are always seen; whatever else is wrong stands under "Options"
    private static readonly string[] SeenFields = ["url", "formats", PromptField, SchemaField];

    /// <summary>
    /// The address to scrape, as typed.
    /// </summary>
    public string Url { get; set; } = "";

    /// <summary>
    /// What to return of the page; a request needs at least one.
    /// </summary>
    public SortedSet<ResultFormat> Formats { get; } = [ResultFormat.Markdown];

    /// <summary>
    /// Whether the screenshot format shows the whole page.
    /// </summary>
    public bool FullPage { get; set; }

    /// <summary>
    /// What a model shall read out of the page, in words.
    /// </summary>
    public string JsonPrompt { get; set; } = "";

    /// <summary>
    /// The JSON schema the answer of the model follows, as typed, empty for none.
    /// </summary>
    public string JsonSchema { get; set; } = "";

    /// <summary>
    /// Whether only the main content is kept, without headers, menus and sidebars.
    /// </summary>
    public bool MainOnly { get; set; } = true;

    /// <summary>
    /// How long to wait after the page is ready, in milliseconds, as typed, empty for no wait.
    /// </summary>
    public string WaitMs { get; set; } = "";

    /// <summary>
    /// Whether the page is loaded as on a phone.
    /// </summary>
    public bool Mobile { get; set; }

    /// <summary>
    /// Whether no cached page is taken.
    /// </summary>
    public bool Fresh { get; set; }

    /// <summary>
    /// When the page is loaded in a browser.
    /// </summary>
    public BrowserMode Mode { get; set; }

    /// <summary>
    /// CSS selector of an element to wait for, empty for none.
    /// </summary>
    public string WaitFor { get; set; } = "";

    /// <summary>
    /// Whether requests to known hosts of ads, tracking and consent banners are left out.
    /// </summary>
    public bool BlockAds { get; set; } = true;

    /// <summary>
    /// Whether a proxy of the pool is used.
    /// </summary>
    public ProxyUse Proxy { get; set; }

    /// <summary>
    /// The country the proxy should be in, empty for any.
    /// </summary>
    public string Country { get; set; } = "";

    /// <summary>
    /// The languages to ask for, one per line or with commas, empty for the default of the settings.
    /// </summary>
    public string Languages { get; set; } = "";

    /// <summary>
    /// CSS selectors of the parts to keep, one per line, empty for the whole page.
    /// </summary>
    public string Include { get; set; } = "";

    /// <summary>
    /// CSS selectors of the parts to leave out, one per line.
    /// </summary>
    public string Exclude { get; set; } = "";

    /// <summary>
    /// Extra request headers, one per line as <c>Name: value</c>.
    /// </summary>
    public string Headers { get; set; } = "";

    /// <summary>
    /// How long the request may take, in milliseconds, as typed, empty for the default.
    /// </summary>
    public string TimeoutMs { get; set; } = "";

    /// <summary>
    /// Whether the site's certificate goes unchecked.
    /// </summary>
    public bool SkipTls { get; set; }

    /// <summary>
    /// Whether PDFs and office documents are read; one that is not fails the page.
    /// </summary>
    public bool ParseDocuments { get; set; } = true;

    /// <summary>
    /// The most pages of a document to read, as typed, empty for the limit of the settings.
    /// </summary>
    public string MaxPages { get; set; } = "";

    /// <summary>
    /// Whether the fetched page is kept in the cache for a later request.
    /// </summary>
    public bool Store { get; set; } = true;

    /// <summary>
    /// The steps to run on the page, in order.
    /// </summary>
    public List<ActionDraft> Actions { get; } = [];

    /// <summary>
    /// The request, only to be sent when the draft is valid: what can't be read is left out or at its default.
    /// </summary>
    public ScrapeRequest Read() => ReadOptions().For(ReadUrl());

    private protected Uri ReadUrl() => AddressOf(Url) ?? new Uri(AnyAddress);

    private protected ScrapeOptions ReadOptions() =>
        new()
        {
            Formats = [.. Formats.Select(FormatOf)],
            Content = ReadContent(),
            Browser = ReadBrowser(),
            Request = ReadTransport(),
            Cache = ReadCache(),
            Documents = ReadDocuments()
        };

    // An empty text would pass as a relative address
    internal static Uri? AddressOf(string text) =>
        DraftText.OrNull(text) is { } address && Uri.TryCreate(address, UriKind.RelativeOrAbsolute, out var url)
            ? url
            : null;

    // Null for an empty field, and with a problem for text that is no schema
    internal static JsonElement? SchemaOf(string text, out string? problem)
    {
        problem = null;
        if (DraftText.OrNull(text) is not { } json) return null;

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind is JsonValueKind.Object) return document.RootElement.Clone();

            problem = "A schema is a JSON object, in curly braces.";
        }
        catch (JsonException exception)
        {
            var line = DraftText.Written((int)(exception.LineNumber ?? 0) + 1);
            problem = $"This is not valid JSON. Look at line {line}.";
        }

        return null;
    }

    // A line without a name and a colon, or with a name that stood before, gives no header
    internal static Dictionary<string, string> HeadersOf(string text)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in DraftText.LinesOf(text))
        {
            var end = line.IndexOf(':', StringComparison.Ordinal);
            if (end > 0) headers.TryAdd(line[..end].TrimEnd(), line[(end + 1)..].TrimStart());
        }

        return headers;
    }

    internal bool NeedsBrowser() =>
        DraftText.NumberOf(WaitMs) > 0
        || DraftText.OrNull(WaitFor) is not null
        || Actions.Count > 0
        || Formats.Contains(ResultFormat.Screenshot);

    private FormatRequest FormatOf(ResultFormat format) =>
        format switch
        {
            ResultFormat.Html => new HtmlFormat(),
            ResultFormat.RawHtml => new RawHtmlFormat(),
            ResultFormat.Links => new LinksFormat(),
            ResultFormat.Images => new ImagesFormat(),
            ResultFormat.Screenshot => new ScreenshotFormat
            {
                FullPage = FullPage
            },
            ResultFormat.Json => new JsonFormat
            {
                Prompt = DraftText.OrNull(JsonPrompt),
                Schema = SchemaOf(JsonSchema, out _)
            },
            ResultFormat.Summary => new SummaryFormat(),
            _ => new MarkdownFormat()
        };

    private ContentOptions ReadContent() =>
        new()
        {
            MainOnly = MainOnly,
            Include = DraftText.LinesOf(Include),
            Exclude = DraftText.LinesOf(Exclude)
        };

    private BrowserOptions ReadBrowser() =>
        new()
        {
            Mode = Mode,
            WaitForMs = DraftText.NumberOf(WaitMs) ?? 0,
            WaitForSelector = DraftText.OrNull(WaitFor),
            Mobile = Mobile,
            BlockAds = BlockAds,
            Actions = [.. Actions.Select(action => action.Read())]
        };

    private RequestOptions ReadTransport()
    {
        var standard = new RequestOptions();

        return standard with
        {
            Headers = HeadersOf(Headers),
            TimeoutMs = DraftText.NumberOf(TimeoutMs) ?? standard.TimeoutMs,
            SkipTlsVerification = SkipTls,
            Proxy = Proxy,
            Country = DraftText.OrNull(Country),
            Languages = DraftText.WordsOf(Languages)
        };
    }

    private CacheOptions ReadCache() =>
        new()
        {
            MaxAgeMs = Fresh ? 0 : null,
            Store = Store
        };

    private DocumentOptions ReadDocuments() =>
        new()
        {
            Parse = ParseDocuments,
            MaxPages = DraftText.NumberOf(MaxPages)
        };

    public static bool IsOption(string field) => !SeenFields.Contains(field);

    public static string ActionField(int index) => $"actions[{index}]";
}
