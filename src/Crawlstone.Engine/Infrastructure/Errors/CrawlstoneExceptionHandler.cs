using System.Globalization;
using Crawlstone.Engine.Infrastructure.Http;
using Microsoft.AspNetCore.Diagnostics;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// Answers a <see cref="CrawlstoneException"/> or a request Kestrel refused; anything else stays a bare 500.
/// </summary>
public sealed class CrawlstoneExceptionHandler(IHostPages? pages = null) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // A page has its own error document
        if (pages is not null && PageRequests.IsPage(httpContext.Request)) return false;
        if (ErrorOf(exception) is not { } error) return false;

        if (error.RetryAfter is { } retryAfter)
            httpContext.Response.Headers.RetryAfter = SecondsOf(retryAfter);

        await WriteAsync(httpContext, error, cancellationToken);
        return true;
    }

    // Each API has its own shape and its own statuses
    private static Task WriteAsync(HttpContext context, CrawlstoneError error, CancellationToken cancellationToken)
    {
        if (CompatErrors.IsCompat(context.Request)) return CompatErrors.WriteAsync(context, error, cancellationToken);

        var problem = Problems.Of(error);
        return TypedResults.Problem(problem).ExecuteAsync(context);
    }

    private static CrawlstoneError? ErrorOf(Exception exception) =>
        exception switch
        {
            CrawlstoneException crawlstone => crawlstone.Error,

            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } =>
                new(ErrorCode.TooLarge, "The request body is too large."),

            BadHttpRequestException =>
                new(ErrorCode.InvalidRequest, "The request cannot be read."),

            _ => null
        };

    private static string SecondsOf(TimeSpan retryAfter) =>
        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
}
