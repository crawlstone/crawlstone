namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// What a proxy did wrong itself, before the site had a say.
/// </summary>
public enum ProxyFault
{
    /// <summary>
    /// No connection to it, or none that is fit for a request.
    /// </summary>
    Unreachable,
    /// <summary>
    /// It refused the password.
    /// </summary>
    WrongPassword,

    /// <summary>
    /// It broke off or stayed silent, mostly for a reason of its own; only its test can tell.
    /// </summary>
    Suspect,

    /// <summary>
    /// It works but opened no connection to this site, for a reason of either.
    /// </summary>
    RefusedSite
}
