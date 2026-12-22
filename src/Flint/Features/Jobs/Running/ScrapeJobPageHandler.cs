using JasperFx.Core;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Flint.Features.Jobs.Running;

public static class ScrapeJobPageHandler
{
    public const string WaitingQueue = "job-pages-waiting";

    // The runner limits the scrape; the wait for a slot before it takes as long as the pages ahead do
    private const int TimeoutInSeconds = 24 * 60 * 60;

    private static readonly TimeSpan RetryAfterStop = 5.Seconds();

    // Any number of pages may wait for slow hosts, and the queue of all jobs has only so many places
    public static async Task<RoutedToEndpointMessage<ScrapeJobPage>?> HandleAsync(
        ScrapeJobPage message, IPageRunner runner, CancellationToken ct)
    {
        var isDone = await runner.RunAsync(message, ct);
        if (isDone) return null;

        var waiting = message with
        {
            Waits = true
        };

        return waiting.ToEndpoint(WaitingQueue);
    }

    public static void Configure(HandlerChain chain)
    {
        chain.ExecutionTimeoutInSeconds = TimeoutInSeconds;

        // The host is stopping, which is no fault of the page
        chain
            .OnException<OperationCanceledException>()
            .ScheduleRetryIndefinitely(RetryAfterStop);

        chain
            .OnAnyException()
            .RetryWithCooldown(1.Seconds(), 10.Seconds())
            .Then
            .CompensatingAction<ScrapeJobPage>(AbandonAsync)
            .And((_, lifecycle, _) => lifecycle.CompleteAsync());
    }

    // A message of its own, so that the database may be away for a moment here too
    private static ValueTask AbandonAsync(ScrapeJobPage message, Exception exception, IMessageBus bus) =>
        bus.PublishAsync(new AbandonJobPage(message.JobId, message.PageId));
}
