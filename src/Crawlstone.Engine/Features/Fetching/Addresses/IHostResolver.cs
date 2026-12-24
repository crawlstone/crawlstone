using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

/// <summary>Looks a name up; throws a `SocketException` when it has no address.</summary>
internal interface IHostResolver
{
    Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken);
}
