namespace Crawlstone.Engine.Features.Proxies;

/// <summary>When pages go through a proxy.</summary>
public enum ProxyPolicy
{
    // Where a site refuses Crawlstone or can't be reached
    Blocked,
    Always,
    Never
}
