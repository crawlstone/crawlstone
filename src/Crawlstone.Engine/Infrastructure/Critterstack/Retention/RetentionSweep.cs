using System.Runtime.CompilerServices;
using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Retention;

/// <summary>
/// Deletes what has expired, once at the start and then every hour.
/// It runs on every instance, and two at once share the work.
/// </summary>
public sealed class RetentionSweep(
    IEnumerable<IRetention> retentions, TimeProvider time, ILogger<RetentionSweep> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    public const int MostAtOnce = 1_000;

    public async Task SweepAsync(CancellationToken cancellationToken)
    {
        foreach (var retention in retentions)
        {
            await TrySweepAsync(retention, cancellationToken);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        do
        {
            await SweepAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    // One table that can't be swept must not keep the others
    private async Task TrySweepAsync(IRetention retention, CancellationToken cancellationToken)
    {
        var total = 0;

        try
        {
            await foreach (var count in DeleteAsync(retention, cancellationToken))
            {
                total += count;
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "{Rows} can't be swept, the next round tries again", retention.Name);
        }
        finally
        {
            if (total > 0) logger.LogInformation("Deleted {Count} expired rows of {Rows}", total, retention.Name);
        }
    }

    // Ends with the first batch that isn't full
    private static async IAsyncEnumerable<int> DeleteAsync(
        IRetention retention, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var most = MostAtOnce;
        int count;

        do
        {
            (most, count) = await DeleteNextAsync(retention, most, cancellationToken);
            yield return count;
        }
        while (count >= most);
    }

    // Rows can be so large that a full batch never ends in time, and then none would ever go
    private static async Task<(int Most, int Count)> DeleteNextAsync(
        IRetention retention, int most, CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                var count = await retention.DeleteNextAsync(most, cancellationToken);
                return (most, count);
            }
            catch (NpgsqlException exception) when (exception.InnerException is TimeoutException && most > 1)
            {
                most = Math.Max(1, most / 10);
            }
        }
    }
}
