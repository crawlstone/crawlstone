using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Firecrawl.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

internal static class CompatActions
{
    // Firecrawl's names and Crawlstone's
    private static readonly Dictionary<string, string> Names =
        new(StringComparer.Ordinal)
        {
            ["wait"] = "wait",
            ["click"] = "click",
            ["write"] = "type",
            ["press"] = "press",
            ["scroll"] = "scroll",
            ["screenshot"] = "screenshot",
            ["scrape"] = "scrape",
            ["executeJavascript"] = "script",
            ["pdf"] = "pdf"
        };

    // And the other way round
    private static readonly Dictionary<string, string> FirecrawlNames =
        Names.ToDictionary(name => name.Value, name => name.Key);

    // What Firecrawl calls a kind of Crawlstone's
    public static string NameOf(string type) => FirecrawlNames[type];

    public static IReadOnlyList<PageAction> Of(IReadOnlyList<NamedOption> sent) => [.. sent.Select(Of)];

    private static PageAction Of(NamedOption sent)
    {
        if (!Names.TryGetValue(sent.Name, out var name))
            throw CompatRefusals.Of(
                sent.Path, $"Crawlstone does not support the action {CompatRefusals.Quote(sent.Name)}.");

        if (sent.Json.ValueKind is not JsonValueKind.Object)
            throw CompatRefusals.Of(sent.Path, $"`{sent.Path}` must be an object with a `type`.");

        var members = JsonObject.Create(sent.Json)!;
        members["type"] = name;

        if (members.Remove("script", out var script)) members["source"] = script;
        if (PixelsOf(members["amount"]) is { } pixels) members["amount"] = pixels;
        // It has its warning, and the picture comes in a format Crawlstone has
        if (name is "screenshot" && members["format"]?.ToString() is "webp") members.Remove("format");

        var json = JsonSerializer.SerializeToElement(members);
        var action = CompatJson.Read<PageAction>(json, sent.Path);

        // Firecrawl takes a quality for a png, where it means nothing
        return action is ScreenshotAction { Format: ImageFormat.Png } shot
            ? shot with
            {
                Quality = null
            }
            : action;
    }

    private static int? PixelsOf(JsonNode? amount) =>
        amount is JsonValue value
        && value.TryGetValue<string>(out var text)
        && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var pixels)
            ? pixels
            : null;
}
