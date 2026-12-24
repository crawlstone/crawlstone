namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>Why a proxy waits for its test in the background.</summary>
public enum ProxyCheckReason
{
    // It is new, was switched on or has other fields than before
    Changed,

    // It is new, one of thousands maybe
    Imported,

    // It is new or different, and the instance that was to test it ended
    Owed,

    // Its rest is over, and this instance claimed the test
    Rested,

    // Pages failed behind it, and a site can have brought that about
    Suspected
}
