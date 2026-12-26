using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Fetch.Actions;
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

        var action = JsonSerializer.SerializeToElement(members);
        return CompatJson.Read<PageAction>(action, sent.Path);
    }

    private static int? PixelsOf(JsonNode? amount) =>
        amount is JsonValue value
        && value.TryGetValue<string>(out var text)
        && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var pixels)
            ? pixels
            : null;
}
