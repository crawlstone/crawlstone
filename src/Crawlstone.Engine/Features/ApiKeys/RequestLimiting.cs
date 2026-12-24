using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Crawlstone.Engine.Features.ApiKeys;

// Hands the limiter to the framework's middleware. A refusal has no body here: the error handling writes it.
public static class RequestLimiting
{
    public static void Configure(RateLimiterOptions options, RequestLimiter limiter)
    {
        options.GlobalLimiter = limiter;
        options.OnRejected = SayWhenToRetry;
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    }

    private static ValueTask SayWhenToRetry(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
            context.HttpContext.Response.Headers.RetryAfter = SecondsOf(wait);

        return ValueTask.CompletedTask;
    }

    // Rounded up, so a caller that waits as told gets through
    private static string SecondsOf(TimeSpan wait) =>
        Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
}
