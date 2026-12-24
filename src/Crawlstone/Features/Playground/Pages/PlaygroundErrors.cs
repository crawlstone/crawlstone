using Crawlstone.Engine.Features;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Features.Playground.Drafts;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>What is wrong with a tab's request, by field: found here or by whoever refused it.</summary>
internal static class PlaygroundErrors
{
    public static IReadOnlyDictionary<string, string> None { get; } = new Dictionary<string, string>();

    private const string Formats = "formats";

    /// <summary>
    /// The messages of a scrape's refusal by the field on the page: what the API says of all formats is about the
    /// prompt or the schema of `json`, since the page offers nothing else that can be wrong there.
    /// </summary>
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

    /// <summary>The refusal's messages by field, none for a failure of another kind.</summary>
    public static IReadOnlyDictionary<string, string> Of(Exception? failure) =>
        failure is CrawlstoneException { Error: { Code: ErrorCode.InvalidRequest, Details: { } details } }
            ? details.ToDictionary(field => field.Key, field => PlaygroundWords.Sentence(string.Join(' ', field.Value)))
            : None;
}
