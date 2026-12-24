using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

public static class BrowserLeaseExtensions
{
    extension(BrowserLease lease)
    {
        // By the guard at the gateway, which has the address from Chrome and so without a dot at its end
        internal bool HasRefused(Uri url)
        {
            var asked = new UriBuilder(url)
            {
                Host = url.Host.TrimEnd('.')
            };

            return lease.Session.FailureAt(asked.Uri)?.Error.Code is ErrorCode.BlockedAddress;
        }
    }
}
