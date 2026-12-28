namespace Crawlstone.Engine.Infrastructure.Shutdown;

/// <summary>
/// The two moments of a stop, for work that is more than one request or message.
/// </summary>
public sealed class ShutdownSignal(IHostApplicationLifetime lifetime) : IDisposable
{
    private readonly CancellationTokenSource _graceOver = new();

    /// <summary>
    /// Cancelled when the host stops: begin nothing new, and finish what is under way.
    /// </summary>
    public CancellationToken Stopping => lifetime.ApplicationStopping;

    /// <summary>
    /// Cancelled when the grace period ends: give up, and leave the work for the next start to take up.
    /// </summary>
    public CancellationToken GraceOver => _graceOver.Token;

    internal Task EndGraceAsync() => _graceOver.CancelAsync();

    public void Dispose() => _graceOver.Dispose();
}
