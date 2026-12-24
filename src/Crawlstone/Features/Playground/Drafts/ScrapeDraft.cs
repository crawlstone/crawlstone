using System.Text.Json;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Features.Playground.Drafts;

/// <summary>A scrape as its fields stand on the page; a new one asks for what the API does by default.</summary>
public sealed class ScrapeDraft
{
    // No fields of the API, which knows them as parts of a format
    public const string PromptField = "json.prompt";

    public const string SchemaField = "json.schema";

    private const string AnyAddress = "https://example.com";

    public string Url { get; set; } = "";

    public SortedSet<ResultFormat> Formats { get; } = [ResultFormat.Markdown];

    public bool FullPage { get; set; }

    // What a model shall read out of the page, in words, as a JSON Schema or both
    public string JsonPrompt { get; set; } = "";

    public string JsonSchema { get; set; } = "";

    public bool MainOnly { get; set; } = true;

    public string WaitMs { get; set; } = "";

    public bool Mobile { get; set; }

    public bool Fresh { get; set; }

    public BrowserMode Mode { get; set; }

    public string WaitFor { get; set; } = "";

    public bool BlockAds { get; set; } = true;

    public ProxyUse Proxy { get; set; }

    public string Country { get; set; } = "";

    public string Languages { get; set; } = "";

    public string Include { get; set; } = "";

    public string Exclude { get; set; } = "";

    public string Headers { get; set; } = "";

    public string TimeoutMs { get; set; } = "";

    public bool SkipTls { get; set; }

    public bool ParseDocuments { get; set; } = true;

    public string MaxPages { get; set; } = "";

    public bool Store { get; set; } = true;

    public List<ActionDraft> Actions { get; } = [];

    /// <summary>The request, only to be sent when nothing was added to the problems.</summary>
    public ScrapeRequest Read(DraftProblems problems) =>
        new()
        {
            Url = ReadUrl(problems),
            Formats = ReadFormats(problems),
            Content = ReadContent(),
            Browser = ReadBrowser(problems),
            Request = ReadTransport(problems),
            Cache = ReadCache(),
            Documents = ReadDocuments(problems)
        };

    private Uri ReadUrl(DraftProblems problems)
    {
        var text = Url.Trim();
        if (text.Length == 0) problems.Add("url", "Enter an address, such as example.com.");
        else if (Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out var url)) return url;
        else problems.Add("url", "This is no web address. Check it for typing errors.");

        return new Uri(AnyAddress);
    }

    private IReadOnlyList<FormatRequest> ReadFormats(DraftProblems problems)
    {
        if (Formats.Count == 0) problems.Add("formats", "Choose at least one format.");

        return [.. Formats.Select(format => FormatOf(format, problems))];
    }

    private FormatRequest FormatOf(ResultFormat format, DraftProblems problems) =>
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
            ResultFormat.Json => ReadJson(problems),
            ResultFormat.Summary => new SummaryFormat(),
            _ => new MarkdownFormat()
        };

    private JsonFormat ReadJson(DraftProblems problems)
    {
        var prompt = DraftText.OrNull(JsonPrompt);
        var schema = DraftText.OrNull(JsonSchema) is { } text ? ReadSchema(text, problems) : null;
        if (prompt is null && string.IsNullOrWhiteSpace(JsonSchema))
            problems.Add(PromptField, "Say what to read out of the page, here or as a schema.");

        return new JsonFormat
        {
            Prompt = prompt,
            Schema = schema
        };
    }

    private static JsonElement? ReadSchema(string text, DraftProblems problems)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind is JsonValueKind.Object) return document.RootElement.Clone();

            problems.Add(SchemaField, "A schema is a JSON object, in curly braces.");
        }
        catch (JsonException exception)
        {
            var line = DraftProblems.Written((int)(exception.LineNumber ?? 0) + 1);
            problems.Add(SchemaField, $"This is not valid JSON. Look at line {line}.");
        }

        return null;
    }

    private ContentOptions ReadContent() =>
        new()
        {
            MainOnly = MainOnly,
            Include = DraftText.LinesOf(Include),
            Exclude = DraftText.LinesOf(Exclude)
        };

    private BrowserOptions ReadBrowser(DraftProblems problems)
    {
        var browser = new BrowserOptions
        {
            Mode = Mode,
            WaitForMs = problems.Number("browser.waitForMs", WaitMs) ?? 0,
            WaitForSelector = DraftText.OrNull(WaitFor),
            Mobile = Mobile,
            BlockAds = BlockAds,
            Actions = [.. Actions.Select((action, index) => action.Read(problems, ActionField(index)))]
        };

        var needsBrowser = browser is not { WaitForMs: 0, WaitForSelector: null, Actions.Count: 0 }
            || Formats.Contains(ResultFormat.Screenshot);

        if (Mode is BrowserMode.Never && needsBrowser)
            problems.Add("browser.mode", "Waits, actions and screenshots need the browser. Choose another mode.");

        return browser;
    }

    private RequestOptions ReadTransport(DraftProblems problems)
    {
        var standard = new RequestOptions();

        return standard with
        {
            Headers = ReadHeaders(problems),
            TimeoutMs = problems.Number("request.timeoutMs", TimeoutMs) ?? standard.TimeoutMs,
            SkipTlsVerification = SkipTls,
            Proxy = Proxy,
            Country = DraftText.OrNull(Country),
            Languages = DraftText.WordsOf(Languages)
        };
    }

    private Dictionary<string, string> ReadHeaders(DraftProblems problems)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in DraftText.LinesOf(Headers))
        {
            var end = line.IndexOf(':', StringComparison.Ordinal);
            var isNew = end > 0 && headers.TryAdd(line[..end].TrimEnd(), line[(end + 1)..].TrimStart());
            if (!isNew) problems.Add("request.headers", "Write each header once, a line for each: Name: value.");
        }

        return headers;
    }

    private CacheOptions ReadCache() =>
        new()
        {
            MaxAgeMs = Fresh ? 0 : null,
            Store = Store
        };

    private DocumentOptions ReadDocuments(DraftProblems problems) =>
        new()
        {
            Parse = ParseDocuments,
            MaxPages = problems.Number("documents.maxPages", MaxPages)
        };

    public static string ActionField(int index) => $"actions[{index}]";
}
