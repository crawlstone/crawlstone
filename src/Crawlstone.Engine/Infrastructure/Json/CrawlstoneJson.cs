using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Infrastructure.Json;

/// <summary>
/// Crawlstone's JSON: camelCase, enums as strings, nulls omitted, dictionary keys as sent.
/// </summary>
public static class CrawlstoneJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;

        // A `null` sent for a list or a nested record is refused instead of failing later
        options.RespectNullableAnnotations = true;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
    }

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Configure(options);
        options.MakeReadOnly(populateMissingResolver: true);

        return options;
    }
}
