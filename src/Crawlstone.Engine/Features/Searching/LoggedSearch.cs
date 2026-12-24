using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Features.Scraping.Requests;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// A search as the request log keeps it: the query, and the options without their secrets. It is written before anybody
/// has checked the request, so a login may stand in the place of a domain or of a code.
/// </summary>
internal static class LoggedSearch
{
    private const string Redacted = "redacted";

    private static readonly Uri AnyPage = new("https://example.org/");

    public static string Of(SearchRequest request)
    {
        var search = request with
        {
            Country = Kept(request.Country, SearchRequestRules.IsCountry),
            Language = Kept(request.Language, SearchRequestRules.IsLanguage),
            IncludeDomains = DomainsOf(request.IncludeDomains),
            ExcludeDomains = DomainsOf(request.ExcludeDomains),
            Scrape = null
        };

        var logged = JsonSerializer.SerializeToNode(search, CrawlstoneJson.Options)!.AsObject();
        if (request.Location is { } location) logged["location"] = location;
        if (request.Scrape is { } scrape) logged["scrape"] = JsonNode.Parse(LoggedOptions.Of(scrape.For(AnyPage)));

        return logged.ToJsonString();
    }

    private static IReadOnlyList<string> DomainsOf(IReadOnlyList<string> sent) =>
        [.. sent.Select(domain => Kept(domain, IsHost)!)];

    private static bool IsHost(string? domain) => Domains.HostOf(domain) is not null;

    private static string? Kept(string? sent, Func<string?, bool> isTaken) =>
        isTaken(sent)
            ? sent
            : Redacted;
}
