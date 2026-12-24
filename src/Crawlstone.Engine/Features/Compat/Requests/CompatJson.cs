using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>
/// Reads what Firecrawl's clients send. Unknown fields are no mistake, and a number or a boolean may be a string.
/// </summary>
internal static class CompatJson
{
    private static readonly JsonSerializerOptions Options = Create();

    public static async Task<T> ReadBodyAsync<T>(HttpRequest request, CancellationToken cancellationToken)
    {
        var body = await ParseAsync(request, cancellationToken);
        if (body.ValueKind is not JsonValueKind.Object)
            throw CompatRefusals.Of("The request body must be a JSON object.");

        return Read<T>(body, path: "");
    }

    /// <summary>Reads a part of a body; the path is where it stands there.</summary>
    public static T Read<T>(JsonElement json, string path)
    {
        try
        {
            return json.Deserialize<T>(Options) ?? throw new JsonException();
        }
        catch (JsonException exception)
        {
            // The exception's own words quote what was sent, and its path the names in it
            var field = SentNames.InPath(Join(path, exception.Path));
            throw CompatRefusals.Of(field, $"`{field}` has a value Crawlstone cannot read.", exception);
        }
    }

    // Whatever content type it names, since a client that forgets the header still sends JSON
    private static async Task<JsonElement> ParseAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var body = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body, Options, cancellationToken);
            ReadStrings(body);

            return body;
        }
        catch (JsonException exception)
        {
            throw CompatRefusals.Of("The request body is not valid JSON.", exception);
        }
        catch (InvalidOperationException exception)
        {
            throw CompatRefusals.Of("The request body holds a string that is not valid Unicode.", exception);
        }
    }

    // The parser takes half of a surrogate pair, and only whoever reads that string later fails on it
    private static void ReadStrings(JsonElement json)
    {
        switch (json.ValueKind)
        {
            case JsonValueKind.String:
                json.GetString();
                break;
            case JsonValueKind.Array:
                foreach (var item in json.EnumerateArray()) ReadStrings(item);
                break;
            case JsonValueKind.Object:
                foreach (var member in json.EnumerateObject()) ReadMember(member);
                break;
        }
    }

    private static void ReadMember(JsonProperty member)
    {
        _ = member.Name;
        ReadStrings(member.Value);
    }

    // `formats[1]` and `$.quality` are `formats[1].quality`
    private static string Join(string path, string? inner) => $"{path}{inner?[1..]}";

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            AllowDuplicateProperties = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(SkipUnknownMembers)
        };

        options.Converters.Add(new BooleanTextConverter());
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));

        return options;
    }

    // The native records refuse them
    private static void SkipUnknownMembers(JsonTypeInfo type)
    {
        if (type.Kind is JsonTypeInfoKind.Object) type.UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip;
    }
}
