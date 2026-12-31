using Crawlstone.Dashboard.Playground.Drafts;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Requests;
using FluentValidation.Results;

namespace Crawlstone.Dashboard.Playground.Formats;

// What is wrong with a tab's request, by field: found here or by whoever refused it
internal static class PlaygroundErrors
{
    public static IReadOnlyDictionary<string, string> None { get; } = new Dictionary<string, string>();

    private static readonly ScrapeRequestValidator PageRules = new();

    private static readonly CrawlRequestValidator CrawlRules = new();

    private static readonly SearchRequestValidator SearchRules = new();

    private const string Formats = "formats";

    private const string OfScrape = "scrape.";

    public static IReadOnlyDictionary<string, string> Of(Exception? failure, ScrapeDraft draft) =>
        AtJson(Of(failure), draft);

    // Keys by page field: an API message about all formats is shown at json's prompt or schema, which caused it
    private static IReadOnlyDictionary<string, string> AtJson(
        IReadOnlyDictionary<string, string> errors, ScrapeDraft draft)
    {
        if (!errors.TryGetValue(Formats, out var message) || !draft.Formats.Contains(ResultFormat.Json)) return errors;

        var isPrompt = message.StartsWith("The prompt", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(draft.JsonSchema);

        var moved = errors
            .Where(error => error.Key != Formats)
            .Append(new(isPrompt ? ScrapeDraft.PromptField : ScrapeDraft.SchemaField, message));

        return new Dictionary<string, string>(moved);
    }

    // An API message about how pages are scraped, or about one of several patterns, stands at the page's field for it
    public static IReadOnlyDictionary<string, string> Of(Exception? failure, CrawlDraft draft)
    {
        var fields = Of(failure)
            .GroupBy(error => FieldOf(error.Key), error => error.Value)
            .ToDictionary(field => field.Key, field => string.Join(' ', field.Distinct()));

        return AtJson(fields, draft);

        static string FieldOf(string path) =>
            path.StartsWith(OfScrape, StringComparison.Ordinal)
                ? path[OfScrape.Length..]
                : path.Split('[')[0];
    }

    // What a draft's validator found, one message a field
    public static IReadOnlyDictionary<string, string> Of(ValidationResult validation) =>
        validation
            .ToDictionary()
            .ToDictionary(field => field.Key, field => field.Value[0]);

    // The same with what the API would refuse, so nobody mends one field only to hear of the next
    public static IReadOnlyDictionary<string, string> Of(ValidationResult validation, ScrapeDraft draft) =>
        validation.IsValid
            ? Of(validation)
            : WithRefusal(Of(validation), () => CheckPage(draft), refusal => Of(refusal, draft));

    public static IReadOnlyDictionary<string, string> Of(ValidationResult validation, CrawlDraft draft)
    {
        var found = Of(validation);
        if (validation.IsValid) return found;

        // The rules of a crawl stop before those of its pages
        var ofCrawl = WithRefusal(found, () => CheckCrawl(draft), refusal => Of(refusal, draft));
        return WithRefusal(ofCrawl, () => CheckPage(draft), refusal => Of(refusal, (ScrapeDraft)draft));
    }

    public static IReadOnlyDictionary<string, string> Of(ValidationResult validation, SearchDraft draft) =>
        validation.IsValid
            ? Of(validation)
            : WithRefusal(Of(validation), () => SearchRules.ValidateOrRefuse(draft.Read()), Of);

    private static void CheckPage(ScrapeDraft draft)
    {
        var request = draft.Read();
        PageRules.ValidateOrRefuse(request with { Url = TargetUrl.Complete(request.Url) });
    }

    private static void CheckCrawl(CrawlDraft draft)
    {
        var request = draft.ReadCrawl();
        CrawlRules.ValidateOrRefuse(request with { Url = TargetUrl.Complete(request.Url) });
    }

    private static IReadOnlyDictionary<string, string> WithRefusal(
        IReadOnlyDictionary<string, string> found, Action check,
        Func<Exception, IReadOnlyDictionary<string, string>> errorsOf)
    {
        try
        {
            check();
            return found;
        }
        catch (CrawlstoneException refusal)
        {
            // What can't be read is left out of the request, so its part of it says nothing more
            var others = errorsOf(refusal).Where(error => !found.Keys.Any(field => IsSamePart(field, error.Key)));
            return new Dictionary<string, string>(found.Concat(others));
        }
    }

    private static bool IsSamePart(string field, string other) => PartOf(field) == PartOf(other);

    private static string PartOf(string field) =>
        field switch
        {
            Formats or ScrapeDraft.PromptField or ScrapeDraft.SchemaField => Formats,
            _ when field.StartsWith("actions", StringComparison.Ordinal) => "browser.actions",
            _ => field
        };

    // The refusal's messages by field, none for a failure of another kind
    public static IReadOnlyDictionary<string, string> Of(Exception? failure) =>
        failure is CrawlstoneException { Error: { Code: ErrorCode.InvalidRequest, Details: { } details } }
            ? details.ToDictionary(field => field.Key, field => PlaygroundWords.Sentence(string.Join(' ', field.Value)))
            : None;
}
