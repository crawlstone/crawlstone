using JasperFx.Core;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Flint.Features.Jobs.Running;

public static class ScrapeJobPageHandler
{
    // The runner limits the scrape; the wait for a slot before it takes as long as the pages ahead do
    private const int TimeoutInSeconds = 24 * 60 * 60;

    private static readonly TimeSpan RetryAfterStop = 5.Seconds();

    public static Task HandleAsync(ScrapeJobPage message, IPageRunner runner, CancellationToken ct) =>
        runner.RunAsync(message, ct);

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
