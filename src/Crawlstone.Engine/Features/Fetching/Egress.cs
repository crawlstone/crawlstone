namespace Crawlstone.Engine.Features.Fetching;

// How a connection leaves Crawlstone: directly, which includes the system proxy, or through a proxy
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
