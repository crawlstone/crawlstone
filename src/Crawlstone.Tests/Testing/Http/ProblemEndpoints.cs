using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.AspNetCore.Http;
using Wolverine.Http;

namespace Crawlstone.Tests.Testing.Http;

// Endpoints that fail on purpose, for what a caller of the API reads
public static class ProblemEndpoints
{
    public const string Failing = "/api/test/problem/{code}";

    public const string Body = "/api/test/body";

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
}
