namespace Flint.Features.Proxies;

/// <summary>When pages go through a proxy.</summary>
public enum ProxyPolicy
{
    // Where a site refuses Flint or can't be reached
    Blocked,
    Always,
    Never
}
