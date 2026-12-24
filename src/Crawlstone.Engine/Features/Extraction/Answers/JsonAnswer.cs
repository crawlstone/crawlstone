using System.Text.Json;
using Crawlstone.Engine.Features.Extraction.Schemas;

namespace Crawlstone.Engine.Features.Extraction.Answers;

/// <summary>A model's answer as JSON, or what is wrong with it.</summary>
internal sealed record JsonAnswer(JsonElement Value, IReadOnlyList<string> Problems)
{
    // As deep as any reader of Crawlstone's own answer goes
    private const int MaxDepth = 60;

    public static JsonAnswer Read(string text, SchemaValidator? schema, CancellationToken cancellationToken)
    {
        if (Parse(AnswerText.WithoutFence(text)) is not { } value) return Unfit("It is not valid JSON.");
        if (!IsStorable(value)) return Unfit("It holds a null character, broken Unicode or a number out of range.");

        // Without a schema any object will do
        if (schema is null)
            return value.ValueKind is JsonValueKind.Object
                ? new JsonAnswer(value, [])
                : Unfit("It must be a JSON object.");

        return new JsonAnswer(value, schema.ProblemsOf(value, cancellationToken));
    }

    private static JsonAnswer Unfit(string problem) => new(default, [problem]);

    private static JsonElement? Parse(string text)
    {
        var options = new JsonDocumentOptions
        {
            MaxDepth = MaxDepth,
            AllowDuplicateProperties = false
        };

        try
        {
            using var document = JsonDocument.Parse(text, options);

            return document.RootElement.Clone();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    // Postgres refuses these in a job's results, and other readers stumble over them
    private static bool IsStorable(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.String => IsStorable(value.GetTextOrNull()),
            JsonValueKind.Number => value.TryGetDouble(out var number) && double.IsFinite(number),
            JsonValueKind.Array => value.EnumerateArray().All(IsStorable),

            JsonValueKind.Object => value
                .EnumerateObject()
                .All(member => IsStorable(member.GetNameOrNull()) && IsStorable(member.Value)),

            _ => true
        };

    private static bool IsStorable(string? text) => text is not null && !text.Contains('\0');
}
