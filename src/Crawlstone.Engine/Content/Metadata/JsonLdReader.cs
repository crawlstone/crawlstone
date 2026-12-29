using System.Text.Json;
using AngleSharp.Dom;

namespace Crawlstone.Engine.Content.Metadata;

/// <summary>
/// Reads the page's JSON-LD objects, at most 20 of them and 200 KB together.
/// </summary>
public static class JsonLdReader
{
    private const int MaxObjects = 20;

    private const int MaxCharacters = 200 * 1024;

    // Readers of a list of pages stop at 64 levels, and an object stands a few levels down in it
    private static readonly JsonDocumentOptions Options = new()
    {
        MaxDepth = 56
    };

    public static IReadOnlyList<JsonElement> Read(IDocument document)
    {
        var found = new List<JsonElement>();
        var characters = 0;

        foreach (var script in document.QuerySelectorAll("script[type='application/ld+json']"))
        {
            var text = script.TextContent;
            characters += text.Length;
            if (characters > MaxCharacters) break;

            found.AddRange(ObjectsIn(text).Take(MaxObjects - found.Count));
        }

        return found;
    }

    private static IReadOnlyList<JsonElement> ObjectsIn(string text)
    {
        try
        {
            using var json = JsonDocument.Parse(JsonEscapes.WithoutUnstorable(text), Options);
            var root = json.RootElement;

            return root.ValueKind == JsonValueKind.Array
                ? [.. root.EnumerateArray().Where(IsObject).Select(item => item.Clone())]
                : [.. new[] { root }.Where(IsObject).Select(item => item.Clone())];
        }
        catch (JsonException)
        {
            // A broken block says nothing, the rest of the page still does
            return [];
        }
    }

    private static bool IsObject(JsonElement element) => element.ValueKind == JsonValueKind.Object;
}
