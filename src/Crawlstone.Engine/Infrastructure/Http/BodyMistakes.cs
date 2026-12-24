using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// Compares a JSON body with the record it stands for and tells of each field that doesn't fit: where it is and what
/// belongs there. What was sent is never repeated, only the names of its fields, as far as
/// `CallerNames` tells them.
/// </summary>
internal sealed class BodyMistakes
{
    private const int MaxMistakes = 10;

    private readonly JsonSerializerOptions _options;

    // The first mistake of a field counts
    private readonly OrderedDictionary<string, string[]> _found = new(StringComparer.Ordinal);

    private BodyMistakes(JsonSerializerOptions options) => _options = options;

    private bool IsFull => _found.Count >= MaxMistakes;

    /// <summary>Field to message, in the order of the body. A text that is no Unicode may throw.</summary>
    public static IReadOnlyDictionary<string, string[]> Find(
        JsonElement body, Type type, JsonSerializerOptions options)
    {
        var mistakes = new BodyMistakes(options);
        mistakes.Check(body, options.GetTypeInfo(type), path: "");

        return mistakes._found;
    }

    private void Check(JsonElement json, JsonTypeInfo type, string path)
    {
        if (IsFull) return;

        // Whether a field may be null is the field's own rule
        if (json.ValueKind is JsonValueKind.Null && !type.Type.IsValueType) return;

        if (type.Converter is ITaggedConverter tagged)
        {
            CheckTagged(json, tagged, path);
            return;
        }

        switch (type.Kind)
        {
            case JsonTypeInfoKind.Object:
                CheckObject(json, type, path);
                break;
            case JsonTypeInfoKind.Enumerable:
                CheckItems(json, type, path);
                break;
            case JsonTypeInfoKind.Dictionary:
                CheckEntries(json, type, path);
                break;
            default:
                CheckValue(json, type, path);
                break;
        }
    }

    private void CheckObject(JsonElement json, JsonTypeInfo type, string path, string? tag = null)
    {
        if (json.ValueKind is not JsonValueKind.Object)
        {
            Add(path, "must be an object.");
            return;
        }

        var fields = type.Properties
            .Where(property => property.Set is not null || property.AssociatedParameter is not null)
            .ToList();
        var sent = new HashSet<JsonPropertyInfo>();

        foreach (var (index, member) in json.EnumerateObject().Index())
        {
            if (IsFull) return;
            if (member.Name == tag) continue;

            var place = Join(path, member.Name, index);

            if (fields.Find(field => IsNamed(field, member.Name)) is { } field)
            {
                sent.Add(field);
                CheckField(member.Value, field, place);
            }
            else if (RefusesUnknown(type))
            {
                var names = fields.Select(known => known.Name);
                Add(place, $"is no field here. Known are {ListOf(tag is null ? names : names.Prepend(tag))}.");
            }
        }

        foreach (var missing in fields.Where(field => field.IsRequired && !sent.Contains(field)))
        {
            Add(Join(path, missing.Name), "is required.");
        }
    }

    private void CheckField(JsonElement json, JsonPropertyInfo field, string path)
    {
        if (json.ValueKind is JsonValueKind.Null && !field.IsSetNullable)
            Add(path, "must not be null.");

        else if (field.CustomConverter is null)
            Check(json, _options.GetTypeInfo(field.PropertyType), path);
    }

    private void CheckTagged(JsonElement json, ITaggedConverter converter, string path)
    {
        var isName = converter.AcceptsName && json.ValueKind is JsonValueKind.String;
        if (!isName && json.ValueKind is not JsonValueKind.Object)
        {
            Add(path, $"must be an object with `{converter.Tag}`.");
            return;
        }

        var place = isName
            ? path
            : Join(path, converter.Tag);
        var name = isName
            ? json
            : json.TryGetProperty(converter.Tag, out var tag) ? tag : default;

        if (name.ValueKind is not JsonValueKind.String || !converter.Types.TryGetValue(name.GetString()!, out var type))
            Add(place, $"must be one of {ListOf(converter.Types.Keys)}.");

        else if (!isName)
            CheckTagged(json, _options.GetTypeInfo(type), path, converter.Tag);
    }

    // Elsewhere the last one counts, here a name sent twice is refused
    private void CheckTagged(JsonElement json, JsonTypeInfo type, string path, string tag)
    {
        var twice = json
            .EnumerateObject()
            .Index()
            .GroupBy(member => member.Item.Name, StringComparer.Ordinal)
            .Where(members => members.Count() > 1);

        foreach (var members in twice)
        {
            Add(Join(path, members.Key, members.First().Index), "is sent twice.");
        }

        CheckObject(json, type, path, tag);
    }

    private void CheckItems(JsonElement json, JsonTypeInfo type, string path)
    {
        if (json.ValueKind is not JsonValueKind.Array)
        {
            Add(path, "must be a list.");
            return;
        }

        var items = _options.GetTypeInfo(type.ElementType!);
        foreach (var (index, item) in json.EnumerateArray().Index())
        {
            if (IsFull) return;

            Check(item, items, $"{path}[{index}]");
        }
    }

    private void CheckEntries(JsonElement json, JsonTypeInfo type, string path)
    {
        if (json.ValueKind is not JsonValueKind.Object)
        {
            Add(path, "must be an object.");
            return;
        }

        var values = _options.GetTypeInfo(type.ElementType!);
        foreach (var (index, member) in json.EnumerateObject().Index())
        {
            if (IsFull) return;

            Check(member.Value, values, Join(path, member.Name, index));
        }
    }

    private void CheckValue(JsonElement json, JsonTypeInfo type, string path)
    {
        if (!IsUnicode(json))
        {
            Add(path, "holds characters that are no valid Unicode.");
            return;
        }

        try
        {
            json.Deserialize(type);
        }
        catch (JsonException)
        {
            Add(path, ExpectedValue.Of(json, type) is { } expected
                ? $"must be {expected}."
                : "has a value Crawlstone cannot read.");
        }
    }

    // The parser takes half of a surrogate pair, only whoever reads the text fails on it
    private static bool IsUnicode(JsonElement json)
    {
        if (json.ValueKind is not JsonValueKind.String) return true;

        try
        {
            json.GetString();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private void Add(string path, string rule)
    {
        if (!IsFull) _found.TryAdd(path, [$"`{path}` {rule}"]);
    }

    private bool IsNamed(JsonPropertyInfo field, string name)
    {
        var comparison = _options.PropertyNameCaseInsensitive
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return field.Name.Equals(name, comparison);
    }

    private bool RefusesUnknown(JsonTypeInfo type) =>
        (type.UnmappedMemberHandling ?? _options.UnmappedMemberHandling) is JsonUnmappedMemberHandling.Disallow;

    // Of a name nothing may be told of, the place tells which field it is
    private static string Join(string path, string name, int index) =>
        CallerNames.Quoted(name).Length == 0
            ? Join(path, $"(field {index + 1}, whose name cannot be repeated)")
            : Join(path, CallerNames.Told(name));

    private static string Join(string path, string name) =>
        path.Length == 0
            ? name
            : $"{path}.{name}";

    private static string ListOf(IEnumerable<string> names) => ExpectedValue.ListOf(names);
}
