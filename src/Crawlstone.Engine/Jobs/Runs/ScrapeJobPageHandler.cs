using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Shutdown;
using JasperFx.Core;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Crawlstone.Engine.Jobs.Runs;

public static class ScrapeJobPageHandler
{
    public const string WaitingQueue = "job-pages-waiting";

    // The runner limits the scrape; the wait for a slot before it takes as long as the pages ahead do
    private const int TimeoutInSeconds = 24 * 60 * 60;

    private static readonly TimeSpan RetryAfterStop = 5.Seconds();

    // Any number of pages may wait for slow hosts, and the queue of all jobs has only so many places
    public static async Task<RoutedToEndpointMessage<ScrapeJobPage>?> HandleAsync(
        ScrapeJobPage message, IPageRunner runner, DatabaseOutage outage, ShutdownSignal shutdown,
        CancellationToken ct)
    {
        try
        {
            var isDone = await runner.RunAsync(message, ct);
            if (isDone) return null;
        }
        catch (OperationCanceledException)
            when (shutdown.Stopping.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            return Later(message, RetryAfterStop);
        }
        catch (PagePostponedException postponed)
        {
            return Later(message, postponed.After);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Or an outage uses up the retries, and nobody can even give the page up
            await outage.WaitForEndAsync(shutdown.Stopping);
            throw;
        }

        var waiting = message with
        {
            Waits = true
        };

        return waiting.ToEndpoint(WaitingQueue);
    }

    // A message of its own: a retry would count as a failure of the page, and three of them would use them up
    private static RoutedToEndpointMessage<ScrapeJobPage> Later(ScrapeJobPage message, TimeSpan delay)
    {
        var options = new DeliveryOptions
        {
            ScheduleDelay = delay
        };

        return message.ToEndpoint(message.Waits ? WaitingQueue : JobsConfiguration.PageQueue, options);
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
