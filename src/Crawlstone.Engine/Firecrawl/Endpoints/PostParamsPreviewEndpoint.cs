using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// The options a language model makes of a crawl's prompt.
/// Firecrawl has deprecated it, but its SDKs still have it.
/// </summary>
public static class PostParamsPreviewEndpoint
{
    public const string Route = $"{CompatJobRoutes.Crawls}/params-preview";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Crawl)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatParamsPreview> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatJobStarter jobs, CancellationToken cancellationToken) =>
        jobs.PreviewAsync(request, user.Caller, cancellationToken);
}
