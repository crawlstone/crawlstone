namespace Flint.Features.Fetching.Http;

/// <summary>Marks a failure as the proxy's. Its message is shown to callers, so it names no address.</summary>
internal sealed class ProxyFaultException(ProxyFault fault, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public ProxyFault Fault { get; } = fault;

    /// <summary>Whether it turned the connection down by a rule of its own, without having tried the site.</summary>
    public bool IsForbidden { get; init; }
}
