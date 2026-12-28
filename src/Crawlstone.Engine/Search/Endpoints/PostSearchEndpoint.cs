using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Search.Endpoints;

/// <summary>
/// A web search, synchronous.
/// A caller that disconnects cancels it.
/// </summary>
public static class PostSearchEndpoint
{
    public const string Route = "/api/v1/search";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Search)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route, OperationId = "search")]
    public static async Task<SearchResult> Post(
        SearchRequest? request, ClaimsPrincipal user, ISearcher searcher, HttpRequest http,
        CancellationToken cancellationToken)
    {
        // The JSON `null` is a body too
        if (request is null)
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, "The body is empty."));

        var result = await searcher.SearchAsync(request, user.Caller, cancellationToken);

        return WithFiles(result, http);
    }

    private static SearchResult WithFiles(SearchResult result, HttpRequest http)
    {
        return result with
        {
            Web = [.. result.Web.Select(hit => hit with { Page = Addressed(hit.Page) })],
            News = [.. result.News.Select(hit => hit with { Page = Addressed(hit.Page) })]
        };

        ScrapeResult? Addressed(ScrapeResult? page) => page is null ? null : http.WithFiles(page);
    }
}
