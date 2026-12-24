using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Content;

public interface IContentReader
{
    /// <summary>Makes the asked parts of a fetched body; a failure is a CrawlstoneException.</summary>
    Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken);
}
