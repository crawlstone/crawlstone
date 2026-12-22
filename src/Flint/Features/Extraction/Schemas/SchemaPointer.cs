using System.Globalization;
using System.Text.Json;

namespace Flint.Features.Extraction.Schemas;

/// <summary>Follows a `$ref` inside its own document. Any other leads to nothing and is never fetched.</summary>
internal static class SchemaPointer
{
    /// <summary>`path` is the one spelling of the place, whatever escapes the reference uses.</summary>
    public static bool TryResolve(JsonElement root, string reference, out string path, out JsonElement target)
    {
        target = root;
        path = "#";
        if (reference is "#") return true;
        if (!reference.StartsWith("#/", StringComparison.Ordinal)) return false;

        foreach (var part in reference[2..].Split('/'))
        {
            var name = Uri.UnescapeDataString(part).Replace("~1", "/").Replace("~0", "~");
            if (!TryStep(target, name, out target)) return false;

            path = $"{path}/{Escape(name)}";
        }

        return true;
    }

    public static string Escape(string name) => name.Replace("~", "~0").Replace("/", "~1");

    private static bool TryStep(JsonElement parent, string name, out JsonElement child)
    {
        child = default;

        return parent.ValueKind switch
        {
            JsonValueKind.Object => parent.TryGetProperty(name, out child),
            JsonValueKind.Array => TryStep(parent, IndexOf(name), out child),
            _ => false
        };
    }

    private static bool TryStep(JsonElement list, int? index, out JsonElement child)
    {
        child = default;
        if (index is null || index >= list.GetArrayLength()) return false;

        child = list[index.Value];

        return true;
    }

    // `007` is no second name of 7
    private static int? IndexOf(string name)
    {
        var isNumber = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index);

        return isNumber && index.ToString(CultureInfo.InvariantCulture) == name
            ? index
            : null;
    }
}
