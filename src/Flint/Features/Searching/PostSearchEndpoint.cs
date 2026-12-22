using System.Security.Claims;
using Flint.Features.Activity;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Searching;

/// <summary>A web search, synchronous. A caller that disconnects cancels it.</summary>
public static class PostSearchEndpoint
{
    public const string Route = "/api/v1/search";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Search)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route, OperationId = "search")]
    public static Task<SearchResult> Post(
        SearchRequest? request, ClaimsPrincipal user, ISearcher searcher, CancellationToken cancellationToken)
    {
        // The JSON `null` is a body too
        if (request is null) throw new FlintException(new FlintError(ErrorCode.InvalidRequest, "The body is empty."));

        return searcher.SearchAsync(request, user.Caller, cancellationToken);
    }
}
