namespace Crawlstone.Engine.Features.Fetching;

/// <summary>What a proxy did wrong itself, before the site had a say.</summary>
public enum ProxyFault
{
    // No connection to it, or none that is fit for a request
    Unreachable,
    WrongPassword,

    // It broke off or stayed silent, mostly for a reason of its own; only its test can tell
    Suspect,

    // It works and opened no connection to this site, for a reason of either
    RefusedSite
}
