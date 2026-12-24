using System.Security.Claims;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Tests.Features.ApiKeys.Support;

// Endpoints that answer who called them, with and without a policy of their own
public static class CallerEndpoints
{
    public const string Api = "/api/test/caller";

    public const string ApiWithoutPolicy = "/api/test/caller/no-policy";

    public const string ApiForMembers = "/api/test/caller/members";

    public const string CompatWithoutPolicy = "/v2/test/caller/no-policy";

    public const string WithoutPolicy = "/test/caller/no-policy";

    public const string Status = "/api/test/caller/status";

    [Authorize(Policies.Api)]
    [WolverineGet(Api)]
    public static Caller GetApi(ClaimsPrincipal user) => user.Caller;

    [WolverineGet(ApiWithoutPolicy)]
    public static Caller GetApiWithoutPolicy(ClaimsPrincipal user) => user.Caller;

    [WolverinePost(ApiWithoutPolicy)]
    public static Caller PostApiWithoutPolicy(ClaimsPrincipal user) => user.Caller;

    [Authorize(SignInPolicies.Dashboard)]
    [WolverineGet(ApiForMembers)]
    public static Caller GetApiForMembers(ClaimsPrincipal user) => user.Caller;

    [WolverineGet(CompatWithoutPolicy)]
    public static Caller GetCompatWithoutPolicy(ClaimsPrincipal user) => user.Caller;

    [WolverineGet(WithoutPolicy)]
    public static Caller GetWithoutPolicy(ClaimsPrincipal user) => user.Caller;

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Status)]
    public static Caller GetStatus(ClaimsPrincipal user) => user.Caller;
}
