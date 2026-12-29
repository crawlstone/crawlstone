namespace Crawlstone.Engine.Fetch.Http;

// A handler and who uses it; the pool changes both numbers under its lock
internal sealed class PooledSender(HttpMessageInvoker sender, SiteTraffic traffic)
{
    public HttpMessageInvoker Sender { get; } = sender;

    public SiteTraffic Traffic { get; } = traffic;

    public int Users { get; set; }

    public long LastUsed { get; set; }
}
