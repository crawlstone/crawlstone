using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// Firecrawl's <c>parse</c>: reads a file the caller sends.
/// Its size is limited by <c>Fetch:MaxBodyMegabytes</c>, as that of a page.
/// </summary>
public static class PostCompatParseEndpoint
{
    public const string Route = "/v2/parse";

    [RecordedRequest(RequestKind.Parse)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatScrapeResponse> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatParser parser, CancellationToken cancellationToken) =>
        parser.ParseAsync(request, user.Caller, cancellationToken);
}
