using System.Text.Json;
using System.Text.Json.Nodes;
using Flint.Features.Scraping.Requests;
using Flint.Infrastructure.Json;

namespace Flint.Features.Searching;

/// <summary>A search as the request log keeps it: the query, and the scrape options without their secrets.</summary>
internal static class LoggedSearch
{
    private static readonly Uri AnyPage = new("https://example.org/");

    public static string Of(SearchRequest request)
    {
        var search = request with
        {
            Scrape = null
        };

        var logged = JsonSerializer.SerializeToNode(search, FlintJson.Options)!.AsObject();
        if (request.Location is { } location) logged["location"] = location;
        if (request.Scrape is { } scrape) logged["scrape"] = JsonNode.Parse(LoggedOptions.Of(scrape.For(AnyPage)));

        return logged.ToJsonString();
    }
}
