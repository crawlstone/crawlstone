using Crawlstone.Engine.Infrastructure.Shutdown;

namespace Crawlstone.Engine.Infrastructure.Health;

// No health check, since each failed one logs an error and a page waiting for the next start asks every second
/// <summary>
/// Answers the readiness probe with 503 while the host stops, so a proxy sends requests elsewhere.
/// </summary>
public sealed class StoppingProbe(RequestDelegate next, ShutdownSignal shutdown)
{
    public Task InvokeAsync(HttpContext context) =>
        shutdown.Stopping.IsCancellationRequested && context.Request.Path == HealthRoutes.Ready
            ? RefuseAsync(context.Response)
            : next(context);

    private static Task RefuseAsync(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status503ServiceUnavailable;

        return response.WriteAsync("Unhealthy");
    }
}
