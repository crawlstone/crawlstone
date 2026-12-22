using Flint.Infrastructure.Errors;

namespace Flint.Features.Content;

// Reading is all computation: no more pages at once than there are places, so requests are not starved
public sealed class ReadingPlaces(int places, TimeProvider time)
{
    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _free = new(places, places);

    /// <summary>Runs the work once a place is free, for 30 seconds at most.</summary>
    public async Task<T> RunAsync<T>(Func<CancellationToken, T> read, CancellationToken cancellationToken)
    {
        await _free.WaitAsync(cancellationToken);

        try
        {
            return await ReadInTimeAsync(read, cancellationToken);
        }
        finally
        {
            _free.Release();
        }
    }

    // The time starts with the work: waiting for other pages is not this page's fault
    private async Task<T> ReadInTimeAsync<T>(Func<CancellationToken, T> read, CancellationToken cancellationToken)
    {
        using var limit = new CancellationTokenSource(TimeLimit, time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        var token = stop.Token;

        try
        {
            // A library that takes no token may still run after this, which must not keep the place
            return await Task
                .Run(() => read(token), token)
                .WaitAsync(token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var error = new FlintError(ErrorCode.Timeout, "Reading the page took longer than 30 seconds.");
            throw new FlintException(error);
        }
    }
}
