using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// Takes feedback on a search and drops it, as <see cref="PostFeedbackEndpoint"/> does.
/// </summary>
public static class PostSearchFeedbackEndpoint
{
    public const string Route = "/v2/search/{id:guid}/feedback";

    private const int MaxBodyBytes = 100_000;

    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static CompatFeedback Post(Ids ids) => new(ids.New());
}
