using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Dashboard.Playground.Drafts;
using FluentValidation.Results;

namespace Crawlstone.Dashboard.Playground.Formats;

// What is wrong with a tab's request, by field: found here or by whoever refused it
internal static class PlaygroundErrors
{
    public static IReadOnlyDictionary<string, string> None { get; } = new Dictionary<string, string>();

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

    // The refusal's messages by field, none for a failure of another kind
    public static IReadOnlyDictionary<string, string> Of(Exception? failure) =>
        failure is CrawlstoneException { Error: { Code: ErrorCode.InvalidRequest, Details: { } details } }
            ? details.ToDictionary(field => field.Key, field => PlaygroundWords.Sentence(string.Join(' ', field.Value)))
            : None;
}
