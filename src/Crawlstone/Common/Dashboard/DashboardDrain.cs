using Crawlstone.Components.Pages;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Crawlstone.Common.Dashboard;

/// <summary>
/// Ends the circuits as soon as the host stops, and lets none start until the next start.
/// </summary>
// A tab connects again at once, while requests and jobs still end: a circuit let in then would hold the stop up
public sealed class DashboardDrain(RequestDelegate next, ShutdownSignal shutdown)
{
    private const string Circuits = "/_blazor";

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments(Circuits))
            await ConnectAsync(context);
        else if (shutdown.Stopping.IsCancellationRequested && IsPage(context))
            await WaitForNextStartAsync(context);
        else
            await next(context);
    }

    private async Task ConnectAsync(HttpContext context)
    {
        if (shutdown.Stopping.IsCancellationRequested)
        {
            Refuse(context);
            return;
        }

        // Not a farewell, after which the browser would not look for the next start
        await using var ending = shutdown.Stopping.Register(context.Abort);
        await next(context);
    }

    private static void Refuse(HttpContext context)
    {
        // Or the script gets the page that says there is no such address
        if (context.Features.Get<IStatusCodePagesFeature>() is { } pages) pages.Enabled = false;

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
    }

    private static bool IsPage(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>() is not null;

    // Without a circuit the page itself would stay empty
    private static Task WaitForNextStartAsync(HttpContext context)
    {
        var document = new RazorComponentResult<RestartingDocument>
        {
            StatusCode = StatusCodes.Status503ServiceUnavailable
        };

        return document.ExecuteAsync(context);
    }
}
