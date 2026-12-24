namespace Crawlstone.Engine.Infrastructure.Hosting;

/// <summary>The two moments of a stop, for work that is more than a request or a message of its own.</summary>
public sealed class ShutdownSignal(IHostApplicationLifetime lifetime) : IDisposable
{
    private readonly CancellationTokenSource _graceOver = new();

    /// <summary>Begin nothing new, and finish what is under way.</summary>
    public CancellationToken Stopping => lifetime.ApplicationStopping;

    /// <summary>Give up what is still under way, and leave it so that the next start takes it up.</summary>
    public CancellationToken GraceOver => _graceOver.Token;

    internal Task EndGraceAsync() => _graceOver.CancelAsync();

    public void Dispose() => _graceOver.Dispose();
}
