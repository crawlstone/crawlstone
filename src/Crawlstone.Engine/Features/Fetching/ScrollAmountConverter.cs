using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Fetching;

public sealed class ScrollAmountConverter : JsonConverter<ScrollAmount>, IExplainedConverter
{
    private const string Viewport = "viewport";

    private const string Max = "max";

    public string Expected => $"a whole number of pixels, `{Viewport}` or `{Max}`";

    public override ScrollAmount Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.Number && reader.TryGetInt32(out var pixels))
            return new(ScrollUnit.Pixels, pixels);

        var name = reader.TokenType is JsonTokenType.String
            ? reader.GetString()
            : null;

        return name switch
        {
            Viewport => new(ScrollUnit.Viewport),
            Max => new(ScrollUnit.Max),
            _ => throw new JsonException($"`amount` is a number of pixels, `{Viewport}` or `{Max}`")
        };
    }

    public override void Write(Utf8JsonWriter writer, ScrollAmount value, JsonSerializerOptions options)
    {
        if (value.Unit is ScrollUnit.Pixels)
            writer.WriteNumberValue(value.Pixels);
        else
            writer.WriteStringValue(value.Unit is ScrollUnit.Max ? Max : Viewport);
    }
}
