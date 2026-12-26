using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Content;

/// <summary>
/// Turns a fetched body into the parts of a page.
/// </summary>
public interface IContentReader
{
    /// <summary>
    /// Makes the asked parts of a fetched body; a failure is a <c>CrawlstoneException</c>.
    /// </summary>
    Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken);
}
