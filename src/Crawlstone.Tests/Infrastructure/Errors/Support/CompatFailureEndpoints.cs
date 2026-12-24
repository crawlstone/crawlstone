using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Tests.Infrastructure.Errors.Support;

// An endpoint of the compat facade that only a member may call
public static class CompatFailureEndpoints
{
    public const string ForMembers = "/v2/test/members";

    [Authorize(SignInPolicies.Dashboard)]
    [WolverineGet(ForMembers)]
    public static string GetForMembers() => "members";
}
