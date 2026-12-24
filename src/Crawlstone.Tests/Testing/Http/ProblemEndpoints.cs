using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.AspNetCore.Http;
using Wolverine.Http;

namespace Crawlstone.Tests.Testing.Http;

// Endpoints that fail on purpose, for what a caller of the API reads
public static class ProblemEndpoints
{
    public const string Failing = "/api/test/problem/{code}";

    public const string FailingOutsideTheApi = "/test/problem/{code}";

    public const string Bare = "/api/test/bare/{status}";

    public const string BareOfDashboard = "/test/bare/{status}";

    public const string Body = "/api/test/body";

    public const string OtherContentType = "/api/test/content-type";

    public const string Message = "Refused on purpose";

    public const string Secret = "secret-inner-text";

    [WolverineGet(Failing)]
    public static string Fail(ErrorCode code)
    {
        var error = new CrawlstoneError(code, Message)
        {
            RetryAfter = code is ErrorCode.RateLimited
                ? TimeSpan.FromMilliseconds(1500)
                : null,
            Details = code is ErrorCode.InvalidRequest
                ? new Dictionary<string, string[]> { ["url"] = ["Required"] }
                : null
        };

        throw new CrawlstoneException(error, new InvalidOperationException(Secret));
    }

    [WolverineGet(FailingOutsideTheApi)]
    public static string FailOutsideTheApi(ErrorCode code) => Fail(code);

    // What an unread content type gets, before the error handling writes the body
    [WolverineGet(OtherContentType)]
    public static IResult Refuse() => Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

    // As the framework refuses: a status and nothing else
    [WolverineGet(Bare)]
    public static IResult RefuseBare(int status) => Results.StatusCode(status);

    [WolverinePost(BareOfDashboard)]
    public static IResult RefuseDashboard(int status) => Results.StatusCode(status);

    [WolverinePost(Body)]
    public static ProblemBody Echo(ProblemBody body) => body;
}
