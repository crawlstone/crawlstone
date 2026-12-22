namespace Flint.Features.Fetching;

/// <summary>What a proxy did wrong itself, before the site had a say.</summary>
public enum ProxyFault
{
    // No connection to it, or none that is fit for a request
    Unreachable,
    WrongPassword,

    // It works and opened no connection to this site, for a reason of either
    RefusedSite
}
