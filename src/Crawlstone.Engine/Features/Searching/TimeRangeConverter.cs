using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Searching;

public sealed class TimeRangeConverter : JsonConverter<TimeRange>, IExplainedConverter
{
    private static readonly Dictionary<string, TimeRangePreset> Presets =
        new(StringComparer.Ordinal)
        {
            ["day"] = TimeRangePreset.Day,
            ["week"] = TimeRangePreset.Week,
            ["month"] = TimeRangePreset.Month,
            ["year"] = TimeRangePreset.Year
        };

    public string Expected => "`day`, `week`, `month`, `year`, or an object with the days `from` and `to`";

    public override TimeRange Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.String)
        {
            var days = JsonSerializer.Deserialize<Days>(ref reader, options)!;
            return new(null, days.From, days.To);
        }

        return Presets.TryGetValue(reader.GetString()!, out var preset)
            ? new(preset)
            : throw new JsonException($"`timeRange` is one of {string.Join(", ", Presets.Keys)}, or from and to");
    }

    public override void Write(Utf8JsonWriter writer, TimeRange value, JsonSerializerOptions options)
    {
        if (value.Preset is { } preset)
            writer.WriteStringValue(Presets.Single(entry => entry.Value == preset).Key);
        else
            JsonSerializer.Serialize(writer, new Days(value.From, value.To), options);
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record Days(DateOnly? From, DateOnly? To);
}
