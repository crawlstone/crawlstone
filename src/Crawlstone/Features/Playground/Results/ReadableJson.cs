using System.Text.Encodings.Web;
using System.Text.Json;
using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Results;

/// <summary>JSON as a person reads it: indented, and with letters of any language as they are.</summary>
internal static class ReadableJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Of(JsonElement? value) =>
        value is null
            ? "undefined"
            : JsonSerializer.Serialize(value.Value, Options);
}
