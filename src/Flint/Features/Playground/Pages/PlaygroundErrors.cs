using Flint.Features.Playground.Drafts;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Playground.Pages;

/// <summary>What is wrong with a tab's request, by field: found here or by whoever refused it.</summary>
internal static class PlaygroundErrors
{
    public static IReadOnlyDictionary<string, string> None { get; } = new Dictionary<string, string>();

    /// <summary>The refusal's messages by field, none for a failure of another kind.</summary>
    public static IReadOnlyDictionary<string, string> Of(Exception? failure) =>
        failure is FlintException { Error: { Code: ErrorCode.InvalidRequest, Details: { } details } }
            ? details.ToDictionary(field => field.Key, field => PlaygroundWords.Sentence(string.Join(' ', field.Value)))
            : None;
}
