using Crawlstone.Engine.Features;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Playground.Drafts;
using FluentValidation.Results;

namespace Crawlstone.Playground.Formats;

// What is wrong with a tab's request, by field: found here or by whoever refused it
internal static class PlaygroundErrors
{
    public static IReadOnlyDictionary<string, string> None { get; } = new Dictionary<string, string>();

    private const string Formats = "formats";

    // Keys by page field: an API message about all formats is shown at json's prompt or schema, which caused it
    public static IReadOnlyDictionary<string, string> Of(Exception? failure, ScrapeDraft draft)
    {
        var errors = Of(failure);
        if (!errors.TryGetValue(Formats, out var message) || !draft.Formats.Contains(ResultFormat.Json)) return errors;

        var isPrompt = message.StartsWith("The prompt", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(draft.JsonSchema);

        var moved = errors
            .Where(error => error.Key != Formats)
            .Append(new(isPrompt ? ScrapeDraft.PromptField : ScrapeDraft.SchemaField, message));

        return new Dictionary<string, string>(moved);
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
