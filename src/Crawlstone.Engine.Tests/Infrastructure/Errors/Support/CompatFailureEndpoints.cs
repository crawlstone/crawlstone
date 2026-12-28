using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Tests.Testing.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Http;

namespace Crawlstone.Engine.Tests.Infrastructure.Errors.Support;

// Every way an endpoint of the compat facade can fail
// Open, since what they test is the answer and not who may ask; the Engine opens nothing to a caller without a key
public static class CompatFailureEndpoints
{
    public const string Unhandled = "/v2/test/failure";

    public const string ForKeys = "/v2/test/keys";

    public const string Problem = "/v2/test/problem-details";

    public const string NotConfigured = "/v2/test/not-configured";

    [AllowAnonymous]
    [WolverineGet("/v2/test/problem/{code}")]
    public static string Fail(ErrorCode code) => ProblemEndpoints.Fail(code);

    [AllowAnonymous]
    [WolverineGet("/v2/test/status/{status:int}")]
    public static IResult GetStatus(int status) => Results.StatusCode(status);

    // As Kestrel refuses a body
    [AllowAnonymous]
    [WolverineGet("/v2/test/unreadable/{status}")]
    public static string RefuseBody(int status) =>
        throw new BadHttpRequestException(ProblemEndpoints.Secret, status);

    [AllowAnonymous]
    [WolverineGet(Problem)]
    public static IResult GetProblem() => Results.Problem(ProblemEndpoints.Secret, statusCode: 422);

    [AllowAnonymous]
    [WolverineGet(NotConfigured)]
    public static string GetNotConfigured() =>
        throw new CrawlstoneException(new CrawlstoneError(ErrorCode.LlmUnavailable, ProblemEndpoints.Message)
        {
            NotConfigured = true
        });

    [AllowAnonymous]
    [WolverineGet(Unhandled)]
    public static string GetFailure() => throw new InvalidOperationException(ProblemEndpoints.Secret);

    [Authorize(Policies.Api)]
    [WolverineGet(ForKeys)]
    public static string GetForKeys() => "keys";
}
