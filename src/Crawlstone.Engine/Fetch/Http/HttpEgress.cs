namespace Crawlstone.Engine.Fetch.Http;

// A handler of the pool, borrowed until disposed
internal sealed class HttpEgress(HttpMessageInvoker sender, SiteTraffic traffic, Action release) : IDisposable
{
    private int _released;

    // Returns at the headers, the body is still on the wire
    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken) =>
        sender.SendAsync(message, cancellationToken);

    // What requests for the URL moved through the proxy since the last time
    public long TakeTraffic(Uri url) => traffic.Take(url);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0) return;

        release();
    }
}
