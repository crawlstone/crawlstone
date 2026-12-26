using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Http;

// A failure of the proxy; callers see its message, so it names no address
internal sealed class ProxyFaultException(ProxyFault fault, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public ProxyFault Fault { get; } = fault;

    // Whether it turned the connection down by a rule of its own, without having tried the site
    public bool IsForbidden { get; init; }

    // Whether it has too many requests, so that it would have turned down any site
    public bool IsBusy { get; init; }
}
