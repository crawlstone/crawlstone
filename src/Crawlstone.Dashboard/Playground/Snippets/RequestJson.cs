using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Dashboard.Playground.Snippets;

// The body of a request as a person would write it: only what differs from the defaults
internal static class RequestJson
{
    private static readonly JsonSerializerOptions Readable = new(CrawlstoneJson.Options)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Of(ScrapeRequest request)
    {
        var body = WithoutDefaults(request, new ScrapeOptions());
        ShortenFormats(body);

        return body.ToJsonString(Readable);
    }

    public static string Of(SearchRequest request)
    {
        var standard = new SearchRequest
        {
            Query = ""
        };

        var body = WithoutDefaults(request, standard);

        // Empty options are not the same as none: they ask for every page
        if (request.Scrape is { } scrape) body["scrape"] = WithoutDefaults(scrape, new ScrapeOptions());

        return body.ToJsonString(Readable);
    }

    public static string Of(CrawlRequest request)
    {
        var standard = new CrawlRequest
        {
            Url = new Uri("about:blank")
        };

        var body = WithoutDefaults(request, standard);
        if (body["scrape"] is JsonObject scrape) ShortenFormats(scrape);

        return body.ToJsonString(Readable);
    }

    private static JsonObject WithoutDefaults(object request, object standard)
    {
        var body = ObjectOf(request);
        Prune(body, ObjectOf(standard));

        return body;
    }

    private static JsonObject ObjectOf(object value) =>
        JsonSerializer.SerializeToNode(value, value.GetType(), CrawlstoneJson.Options)!.AsObject();

    private static void Prune(JsonObject body, JsonObject standard)
    {
        foreach (var (name, value) in body.ToList())
        {
            var usual = standard[name];
            if (value is JsonObject part && usual is JsonObject usualPart) Prune(part, usualPart);

            var isEmptied = usual is JsonObject && value is JsonObject { Count: 0 };
            var isUsual = isEmptied || JsonNode.DeepEquals(value, usual);
            if (isUsual) body.Remove(name);
        }
    }

    // `"links"` says the same as `{ "type": "links" }`
    private static void ShortenFormats(JsonObject body)
    {
        if (body["formats"] is not JsonArray formats) return;

        for (var index = 0; index < formats.Count; index++)
        {
            if (formats[index] is JsonObject { Count: 1 } format) formats[index] = format["type"]!.DeepClone();
        }
    }
}
