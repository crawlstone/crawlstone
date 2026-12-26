namespace Crawlstone.Engine.Features.Fetching.Http;

// A handler and who uses it; the pool changes both numbers under its lock
internal sealed class PooledSender(HttpMessageInvoker sender)
{
    public HttpMessageInvoker Sender { get; } = sender;

    public int Users { get; set; }

    public long LastUsed { get; set; }
}
