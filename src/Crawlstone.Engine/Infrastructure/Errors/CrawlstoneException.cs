namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// The one exception services throw on purpose; a feature derives its own to say more.
/// </summary>
public class CrawlstoneException(CrawlstoneError error, Exception? inner = null) : Exception(error.Message, inner)
{
    /// <summary>
    /// The failure as the APIs report it.
    /// </summary>
    public CrawlstoneError Error { get; } = error;
}
