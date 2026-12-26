using System.Text.Json;
using Crawlstone.Engine.Features.Extraction.Schemas;

namespace Crawlstone.Engine.Features.Extraction;

// What may be asked of a model, checked before the page is fetched
internal static class JsonQueryRules
{
    private const int MaxPromptLength = 10_000;

    // What is wrong as a sentence for the caller, or null
    public static string? ProblemOf(JsonQuery query)
    {
        if (query.Schema is null && string.IsNullOrWhiteSpace(query.Prompt))
            return "`json` needs a schema or a prompt.";
        if (query.Prompt is { Length: > MaxPromptLength })
            return $"The prompt of `json` can have up to {MaxPromptLength} characters.";

        return query.Schema is { } schema
            ? SchemaRules.ProblemOf(schema)
            : null;
    }
}
