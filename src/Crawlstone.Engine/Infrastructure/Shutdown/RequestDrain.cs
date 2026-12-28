using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Engine.Infrastructure.Shutdown;

/// <summary>
/// Refuses new POST requests of the APIs while the host stops and cuts off what runs past the grace period.
/// Other requests are still answered, so that a client can look after its jobs.
/// </summary>
public sealed class RequestDrain(RequestDelegate next, RunningRequests running, ShutdownSignal shutdown)
{
    // About as long as the next instance takes to start
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(10);

    public async Task InvokeAsync(HttpContext context)
    {
        if (!ApiRoutes.IsApi(context.Request))
        {
            await next(context);
            return;
        }

        using var request = running.TryBegin();
        if (request is null && HttpMethods.IsPost(context.Request.Method)) throw Stopping();

        await RunAsync(context);
    }

    private async Task RunAsync(HttpContext context)
    {
        var aborted = context.RequestAborted;
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(aborted, shutdown.GraceOver);
        context.RequestAborted = ending.Token;

        try
        {
            await next(context);
        }
        catch (OperationCanceledException exception)
            when (ending.IsCancellationRequested && !aborted.IsCancellationRequested)
        {
            throw CutOff(exception);
        }
        finally
        {
            // Or the answer to the failure would be cut off as well
            context.RequestAborted = aborted;
        }
    }

    private static CrawlstoneException Stopping()
    {
        var error = new CrawlstoneError(ErrorCode.Unavailable, "Crawlstone is restarting. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        };

        return new CrawlstoneException(error);
    }

    // Not a status that clients repeat by themselves: the request may have sent a form
    private static CrawlstoneException CutOff(Exception exception) =>
        new(
            new CrawlstoneError(ErrorCode.Unprocessable, "Crawlstone stopped while it worked on this request."),
            exception);
}
