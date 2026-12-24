using JasperFx.Core;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Crawlstone.Engine.Features.Jobs.Running;

public static class AbandonJobPageHandler
{
    public static Task HandleAsync(AbandonJobPage message, PageFinisher finisher, CancellationToken ct) =>
        finisher.FinishAsync(message.JobId, message.PageId, PageOutcome.Unexpected, ct);

    public static void Configure(HandlerChain chain) =>
        chain
            .OnAnyException()
            .ScheduleRetry(5.Seconds(), 30.Seconds(), 2.Minutes(), 10.Minutes());
}
