using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

internal sealed class DnsHostResolver : IHostResolver
{
    // The system's lookup can't be interrupted on Linux, so a cancelled one is left behind
    public async Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken) =>
        await Dns.GetHostAddressesAsync(host, cancellationToken).WaitAsync(cancellationToken);
}
