namespace Crawlstone.Engine.Features.Proxies.Selection;

/// <summary>
/// What became of a page behind a proxy, as far as the proxy is concerned.
/// </summary>
public enum ProxyOutcome
{
    /// <summary>
    /// The site answered, whatever it said.
    /// </summary>
    Worked,

    /// <summary>
    /// The site refused this address, and may take another.
    /// </summary>
    Blocked,

    /// <summary>
    /// The site was not reached; it or the proxy may be at fault.
    /// </summary>
    SiteUnreachable,

    /// <summary>
    /// Most likely the proxy is at fault, which its test decides.
    /// </summary>
    Suspect,
    /// <summary>
    /// The proxy was not reached.
    /// </summary>
    Unreachable,
    /// <summary>
    /// The proxy refused its user name or password.
    /// </summary>
    WrongPassword
}
