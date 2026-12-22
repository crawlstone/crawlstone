using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Errors;

namespace Flint.Infrastructure.Hosting;

/// <summary>
/// Refuses new work of the API while the host stops, and cuts off what is still under way when the grace period ends.
/// Reading goes on, so that a client can still look after its jobs.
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

    private static FlintException Stopping()
    {
        var error = new FlintError(ErrorCode.Unavailable, "Flint is restarting. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        };

        return new FlintException(error);
    }

    // Not a status that clients repeat by themselves: the request may have sent a form
    private static FlintException CutOff(Exception exception) =>
        new(new FlintError(ErrorCode.Unprocessable, "Flint stopped while it worked on this request."), exception);
}
