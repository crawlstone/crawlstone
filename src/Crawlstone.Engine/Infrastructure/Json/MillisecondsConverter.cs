using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Infrastructure.Json;

/// <summary>
/// Writes a duration in whole milliseconds, as both APIs give <c>durationMs</c>.
/// </summary>
public sealed class MillisecondsConverter : JsonConverter<TimeSpan>
{
    public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        TimeSpan.FromMilliseconds(reader.GetInt64());

    public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options) =>
        writer.WriteNumberValue((long)value.TotalMilliseconds);
}
