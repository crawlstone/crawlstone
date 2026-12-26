using System.Threading.Channels;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// Tells this instance at once that a job has something to deliver.
/// A lost call only makes the delivery late.
/// </summary>
public sealed class WebhookCalls
{
    private const int MostWaiting = 10_000;

    private readonly Channel<Guid> _jobs = Channel.CreateBounded<Guid>(new BoundedChannelOptions(MostWaiting)
    {
        FullMode = BoundedChannelFullMode.DropWrite
    });

    public void Call(Guid jobId) => _jobs.Writer.TryWrite(jobId);

    public IAsyncEnumerable<Guid> ReadAsync(CancellationToken cancellationToken) =>
        _jobs.Reader.ReadAllAsync(cancellationToken);
}
