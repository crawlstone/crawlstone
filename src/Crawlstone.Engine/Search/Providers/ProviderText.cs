using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Search.Providers;

// Engines cut texts through an emoji; .NET reads no half of one, and a single hit would fail the whole answer
internal sealed partial class ProviderText : JsonConverter<string>
{
    private const string Unknown = @"\ufffd";

    public static JsonSerializerOptions Options { get; } = NewOptions();

    public static string? Of(JsonElement text) => text.Deserialize<string>(Options);

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            return reader.GetString();
        }
        catch (InvalidOperationException) when (reader.TokenType is JsonTokenType.String)
        {
            var written = reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan.ToArray();

            return Mended(Encoding.UTF8.GetString(written));
        }
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);

    private static JsonSerializerOptions NewOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new ProviderText());

        return options;
    }

    private static string? Mended(string written)
    {
        var whole = Escapes().Replace(written, escape => escape.Groups["half"].Success ? Unknown : escape.Value);

        return JsonSerializer.Deserialize<string>($"\"{whole}\"");
    }

    // A pair first, then what is left of one; any other escape is passed, or `\\ud83d` would look like a half
    [GeneratedRegex(
        @"\\u[dD][89abAB][0-9a-fA-F]{2}\\u[dD][c-fC-F][0-9a-fA-F]{2}|(?<half>\\u[dD][89a-fA-F][0-9a-fA-F]{2})|\\.")]
    private static partial Regex Escapes();
}
