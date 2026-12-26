using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies.Imports;

/// <summary>
/// One line of a list that holds a proxy.
/// </summary>
/// <param name="Number">The line number.</param>
/// <param name="Proxy">The proxy the line names.</param>
public sealed record ProxyLine(int Number, ProxyDetails Proxy);
