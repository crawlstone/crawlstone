using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

// A page that comes once its gate opens, or never without one, and what its reader does meanwhile
public sealed class HeldVisit(Task? gate = null, RequestDelegate? answer = null)
{
    private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly Task _gate = gate ?? new TaskCompletionSource().Task;

    public Task Left => _left.Task;

    // With an end of its own: a request that was refused before it was sent never arrives
    public Task Arrived => _arrived.Task.WaitAsync(Timeouts.Tracked, TimeProvider.System);

    public async Task AnswerAsync(HttpContext context)
    {
        _arrived.TrySetResult();

        try
        {
            await _gate.WaitAsync(context.RequestAborted);
        }
        finally
        {
            _left.TrySetResult();
        }

        if (answer is not null) await answer(context);
    }
}
