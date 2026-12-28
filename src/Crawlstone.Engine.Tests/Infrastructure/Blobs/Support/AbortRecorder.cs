using Microsoft.AspNetCore.Http.Features;

namespace Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;

// A request whose client is still there, until the server breaks off
public sealed class AbortRecorder : IHttpRequestLifetimeFeature
{
    public bool IsAborted { get; private set; }

    public CancellationToken RequestAborted { get; set; }

    public void Abort() => IsAborted = true;
}
