using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// Takes feedback on a request and drops it, since agents send some after their work.
/// </summary>
public static class PostFeedbackEndpoint
{
    public const string Route = "/v2/feedback";

    private const int MaxBodyBytes = 100_000;

    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static CompatFeedback Post(Ids ids) => new(ids.New());
}
