using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Hosting;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// Delivers the events of all jobs. The rows are the truth, so a restart or another instance goes on where this one
/// ended; at worst the receiver gets the same `id` twice.
/// </summary>
internal sealed class WebhookSender(
    WebhookLanes lanes, WebhookCalls calls, WebhookBodies bodies, WebhookClient client, JobRequests requests,
    NetworkClock clock, ShutdownSignal shutdown, TimeProvider time, ILogger<WebhookSender> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    // Of jobs, each with its few deliveries at once. After each batch the next job in line has its turn
    private const int MostAtOnce = 32;

    // As long as this instance has the lane, or another one sends the same again
    private static readonly TimeSpan[] SettlePauses =
        [TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)];

    private readonly SemaphoreSlim _places = new(MostAtOnce);

    private readonly Lock _changing = new();

    // Those a task here works on, and whether they were called again meanwhile
    private readonly Dictionary<Guid, bool> _busy = [];

    private readonly HashSet<Task> _working = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // With the first word of the stop, so the last answers come while the pages end
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, shutdown.Stopping);
        await Task.WhenAll(ListenAsync(ending.Token), LookAsync(ending.Token));

        // What is on its way gets its answer, or the receiver has it twice
        await Task.WhenAll(ListWorking());
    }

    private async Task ListenAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var jobId in calls.ReadAsync(stoppingToken))
            {
                Begin(jobId, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host stops
        }
    }

    // For retries, and for what another instance left behind
    private async Task LookAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                foreach (var jobId in await lanes.ListFreeAsync(stoppingToken))
                {
                    Begin(jobId, stoppingToken);
                }

                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "The webhooks can't be read, the next round tries again");
                await WaitAsync(timer, stoppingToken);
            }
        }
    }

    private static async Task WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // The host stops
        }
    }

    private void Begin(Guid jobId, CancellationToken stoppingToken)
    {
        lock (_changing)
        {
            if (_busy.ContainsKey(jobId))
            {
                _busy[jobId] = true;
                return;
            }

            _busy.Add(jobId, false);
            var work = Task.Run(() => WorkAsync(jobId, stoppingToken), CancellationToken.None);
            _working.Add(work);
            _ = work.ContinueWith(Forget, TaskScheduler.Default);
        }
    }

    private void Forget(Task work)
    {
        lock (_changing) _working.Remove(work);
    }

    private Task[] ListWorking()
    {
        lock (_changing) return [.. _working];
    }

    private async Task WorkAsync(Guid jobId, CancellationToken stoppingToken)
    {
        try
        {
            do
            {
                await DeliverAsync(jobId, stoppingToken);
            }
            while (IsCalledAgain(jobId));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            Leave(jobId);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The webhook of job {JobId} failed, it is tried again", jobId);
            Leave(jobId);
        }
    }

    // One step with the leaving, or a call in between would be lost
    private bool IsCalledAgain(Guid jobId)
    {
        lock (_changing)
        {
            var isCalled = _busy[jobId];

            if (isCalled) _busy[jobId] = false;
            else _busy.Remove(jobId);

            return isCalled;
        }
    }

    private void Leave(Guid jobId)
    {
        lock (_changing) _busy.Remove(jobId);
    }

    private async Task DeliverAsync(Guid jobId, CancellationToken stoppingToken)
    {
        var hasMore = true;

        while (hasMore)
        {
            hasMore = await DeliverNextAsync(jobId, stoppingToken);
        }
    }

    private async Task<bool> DeliverNextAsync(Guid jobId, CancellationToken stoppingToken)
    {
        await _places.WaitAsync(stoppingToken);

        try
        {
            var batch = await lanes.TakeAsync(jobId, stoppingToken);
            if (batch is null) return false;

            var results = await SendAsync(batch);
            await SettleAsync(batch, results);

            return true;
        }
        finally
        {
            _places.Release();
        }
    }

    // What the receiver answered is known here alone, and it would get events twice whose answers are lost
    private async Task SettleAsync(WebhookBatch batch, IReadOnlyList<WebhookResult> results)
    {
        foreach (var pause in SettlePauses)
        {
            try
            {
                await lanes.SettleAsync(batch, results, CancellationToken.None);
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception, "The answers to job {JobId} can't be saved, it is tried again", batch.Job.Id);
                await Task.Delay(pause, clock.Provider);
            }
        }

        await lanes.SettleAsync(batch, results, CancellationToken.None);
    }

    private async Task<IReadOnlyList<WebhookResult>> SendAsync(WebhookBatch batch)
    {
        JobWebhook webhook;

        try
        {
            webhook = requests.WebhookOf(batch.Job)!;
        }
        catch (CrawlstoneException exception)
        {
            // The key to the job's request is lost, and with it the address
            return [.. batch.Deliveries.Select(_ => WebhookResult.Pointless(exception.Error.Message))];
        }

        return await Task.WhenAll(batch.Deliveries.Select(delivery => SendAsync(batch.Job, webhook, delivery)));
    }

    // Not the host's token: a delivery that is cut off may have arrived all the same
    private async Task<WebhookResult> SendAsync(Job job, JobWebhook webhook, WebhookDelivery delivery)
    {
        try
        {
            var body = await bodies.WriteAsync(job, webhook, delivery, CancellationToken.None);

            return body is null
                ? WebhookResult.Pointless("The page has expired.")
                : await client.SendAsync(webhook, job.Facade, body, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // It counts as a try, or this one would come first again and again
            logger.LogWarning(exception, "The delivery {DeliveryId} can't be sent", delivery.Id);
            return WebhookResult.Unsent("Crawlstone failed on this event.");
        }
    }
}
