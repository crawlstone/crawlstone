namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// How a connection leaves Crawlstone: directly, which includes the system proxy, or through a proxy.
/// </summary>
internal sealed record Egress
{
    public static Egress Direct { get; } = new();

    public EgressProxy? Proxy { get; private init; }

    public static Egress Through(EgressProxy proxy) =>
        new()
        {
            Proxy = proxy
        };
}
