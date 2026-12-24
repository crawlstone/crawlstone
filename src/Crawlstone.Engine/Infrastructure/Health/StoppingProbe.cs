using Crawlstone.Engine.Infrastructure.Hosting;

namespace Crawlstone.Engine.Infrastructure.Health;

/// <summary>
/// Answers the readiness probe while the host stops, so a proxy in front sends the next request elsewhere. No health
/// check, since each failed one is an error in the log and a page that waits for the next start asks every second.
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
