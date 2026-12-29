using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Authorization;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

// Takes every request of a Firecrawl client no other endpoint takes, and says what to use instead
internal static class UnsupportedRoutes
{
    private const string NoOldVersion =
        "Crawlstone has Firecrawl's `/v2` alone, and Firecrawl has shut its older versions down too. Update your SDK, "
        + "or call the same path under `/v2`.";

    private const string NoExtract =
        "Firecrawl has shut `/v2/extract` down. Use `/v2/scrape` or `/v2/batch/scrape` with the format `json`.";

    private const string NoAgent =
        "Crawlstone has no agent. Use `/v2/search` with `scrapeOptions`, or `/v2/scrape` with the format `json`.";

    private const string NoSession =
        "Crawlstone opens no browser session. Send `actions` to `/v2/scrape` instead.";

    private const string NoOwnIndex =
        "Crawlstone has none of Firecrawl's own indexes. Use `/v2/search`, for papers with the category `research`.";

    private const string OfTheCloud = "This is a service of Firecrawl's cloud, which Crawlstone does not have.";

    private static readonly (string Route, string Sentence)[] Missing =
    [
        ("/v2/agent/{**path}", NoAgent),
        ("/v2/browser/{**path}", NoSession),
        ("/v2/interact/{**path}", NoSession),
        ("/v2/scrape/{id}/interact/{**path}", NoSession),
        ("/v2/scrape/{id}", "Crawlstone does not keep the answer of a scrape. Send the address to `/v2/scrape` again."),
        ("/v2/crawl/params-preview", "Crawlstone does not preview a crawl. Send its options to `/v2/crawl`."),
        ("/v2/monitor/{**path}", "Crawlstone has no monitors. Start a crawl on a schedule of your own instead."),
        ("/v2/search/developer/{**path}", NoOwnIndex),
        ("/v2/search/gov/{**path}", NoOwnIndex),
        ("/v2/search/research/{**path}", NoOwnIndex),
        ("/v2/support/{**path}", OfTheCloud),
        ("/v2/team/threat-protection/{**path}", OfTheCloud),
        ("/v2/team/web-bot-auth/{**path}", OfTheCloud)
    ];

    public static void MapUnsupportedRoutes(this IEndpointRouteBuilder endpoints)
    {
        endpoints
            .MapUnknownRoutes("v2", noSuchId: "There is no such job.")
            .RequireAuthorization(Policies.Api);

        foreach (var (route, sentence) in Missing)
        {
            endpoints
                .MapRefusal(route, ErrorCode.NotFound, sentence)
                .RequireAuthorization(Policies.Api);
        }

        endpoints
            .MapRefusal("/v2/extract/{**path}", ErrorCode.Gone, NoExtract)
            .RequireAuthorization(Policies.Api);

        // Open, since Firecrawl tells everybody the same
        endpoints
            .MapRefusal("/v1/{**path}", ErrorCode.Gone, NoOldVersion)
            .AllowAnonymous();
        endpoints
            .MapRefusal("/v0/{**path}", ErrorCode.Gone, NoOldVersion)
            .AllowAnonymous();
    }

    private static IEndpointConventionBuilder MapRefusal(
        this IEndpointRouteBuilder endpoints, string route, ErrorCode code, string sentence)
    {
        RequestDelegate refuse = _ => throw new CrawlstoneException(new CrawlstoneError(code, sentence));

        return endpoints
            .Map(route, refuse)
            .ExcludeFromDescription();
    }
}
