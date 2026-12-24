using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Tests.Testing.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Http;

namespace Crawlstone.Tests.Infrastructure.Errors.Support;

// Every way an endpoint of the compat facade can fail
public static class CompatFailureEndpoints
{
    public const string Unhandled = "/v2/test/failure";

    public const string ForKeys = "/v2/test/keys";

    public const string ForMembers = "/v2/test/members";

    public const string Problem = "/v2/test/problem-details";

    public const string NotConfigured = "/v2/test/not-configured";

    [WolverineGet("/v2/test/problem/{code}")]
    public static string Fail(ErrorCode code) => ProblemEndpoints.Fail(code);

    [WolverineGet("/v2/test/status/{status:int}")]
    public static IResult GetStatus(int status) => Results.StatusCode(status);

    // As Kestrel refuses a body
    [WolverineGet("/v2/test/unreadable/{status}")]
    public static string RefuseBody(int status) =>
        throw new BadHttpRequestException(ProblemEndpoints.Secret, status);

    [WolverineGet(Problem)]
    public static IResult GetProblem() => Results.Problem(ProblemEndpoints.Secret, statusCode: 422);

    [WolverineGet(NotConfigured)]
    public static string GetNotConfigured() =>
        throw new CrawlstoneException(new CrawlstoneError(ErrorCode.LlmUnavailable, ProblemEndpoints.Message)
        {
            NotConfigured = true
        });

    [WolverineGet(Unhandled)]
    public static string GetFailure() => throw new InvalidOperationException(ProblemEndpoints.Secret);

    [Authorize(Policies.Api)]
    [WolverineGet(ForKeys)]
    public static string GetForKeys() => "keys";

    [Authorize(SignInPolicies.Dashboard)]
    [WolverineGet(ForMembers)]
    public static string GetForMembers() => "members";
}
