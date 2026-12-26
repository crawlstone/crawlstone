using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

// Looks a name up; throws a `SocketException` when it has no address
internal interface IHostResolver
{
    Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken);
}
