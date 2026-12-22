using System.Globalization;
using Flint.Infrastructure.Http;
using Microsoft.AspNetCore.Diagnostics;

namespace Flint.Infrastructure.Errors;

// Answers a FlintException or a request Kestrel refused; anything else stays the framework's bare 500
public sealed class FlintExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // A page has its own error document
        if (PageRequests.IsPage(httpContext.Request) || ErrorOf(exception) is not { } error) return false;

        if (error.RetryAfter is { } retryAfter)
            httpContext.Response.Headers.RetryAfter = SecondsOf(retryAfter);

        await WriteAsync(httpContext, error, cancellationToken);
        return true;
    }

    // Each API has its own shape and its own statuses
    private static Task WriteAsync(HttpContext context, FlintError error, CancellationToken cancellationToken)
    {
        if (CompatErrors.IsCompat(context.Request)) return CompatErrors.WriteAsync(context, error, cancellationToken);

        var problem = Problems.Of(error);
        return TypedResults.Problem(problem).ExecuteAsync(context);
    }

    private static FlintError? ErrorOf(Exception exception) =>
        exception switch
        {
            FlintException flint => flint.Error,

            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } =>
                new(ErrorCode.TooLarge, "The request body is too large."),

            BadHttpRequestException =>
                new(ErrorCode.InvalidRequest, "The request cannot be read."),

            _ => null
        };

    private static string SecondsOf(TimeSpan retryAfter) =>
        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
}
