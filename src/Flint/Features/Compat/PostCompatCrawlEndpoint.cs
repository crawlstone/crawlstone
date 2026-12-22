using System.Security.Claims;
using Flint.Features.Activity;
using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>Firecrawl's start of a crawl. Its body is read by `CompatJson`, as that of a scrape.</summary>
public static class PostCompatCrawlEndpoint
{
    public const string Route = CompatJobRoutes.Crawls;

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Crawl)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatJobStarted> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatJobStarter jobs, CancellationToken cancellationToken) =>
        jobs.StartCrawlAsync(request, user.Caller, cancellationToken);
}
