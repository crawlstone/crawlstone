namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Whether a request goes through a proxy of the pool.
/// </summary>
public enum ProxyUse
{
    /// <summary>
    /// As the pool's policy says, and when the direct way is refused.
    /// </summary>
    Auto,
    /// <summary>
    /// Never.
    /// </summary>
    Never,
    /// <summary>
    /// Every attempt.
    /// </summary>
    Always
}
