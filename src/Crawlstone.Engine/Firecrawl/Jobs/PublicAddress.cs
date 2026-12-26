using Crawlstone.Engine.Firecrawl.Options;
using Crawlstone.Engine.Firecrawl.Requests;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// The address in front of a link to Crawlstone itself
internal sealed class PublicAddress(IOptions<PublicAddressOptions> options)
{
    private readonly string _configured = options.Value.PublicUrl.TrimEnd('/');

    // For a link that leaves without a request, as a webhook's does; null when none is configured
    public string? WithoutRequest => _configured.Length == 0
        ? null
        : _configured;

    // The address the caller used: the SDK follows a link to its own scheme, host and port alone
    public string For(HttpRequest request)
    {
        var isSameHost = WithoutRequest is { } configured
            && string.Equals(new Uri(configured).Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase);

        return isSameHost
            ? _configured
            : request.Origin;
    }
}
