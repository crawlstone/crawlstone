namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// Why a proxy waits for its test in the background.
/// </summary>
public enum ProxyCheckReason
{
    /// <summary>
    /// It is new, was switched on or has other fields than before.
    /// </summary>
    Changed,

    /// <summary>
    /// It is new from an import, which can bring thousands.
    /// </summary>
    Imported,

    /// <summary>
    /// It is new or different, and no instance has tested it in time.
    /// </summary>
    Owed,

    /// <summary>
    /// Its rest is over, and this instance claimed the test.
    /// </summary>
    Rested,

    /// <summary>
    /// Pages failed behind it, which the site can have caused.
    /// </summary>
    Suspected
}
