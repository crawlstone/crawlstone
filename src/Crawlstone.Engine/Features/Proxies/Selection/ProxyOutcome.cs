namespace Crawlstone.Engine.Features.Proxies.Selection;

/// <summary>What became of a page behind a proxy, as far as the proxy is concerned.</summary>
public enum ProxyOutcome
{
    // The site answered, whatever it said
    Worked,

    // The site refused this address, and may take another
    Blocked,

    // Either of the two may be at fault
    SiteUnreachable,

    // Most likely the proxy, which its test decides
    Suspect,
    Unreachable,
    WrongPassword
}
