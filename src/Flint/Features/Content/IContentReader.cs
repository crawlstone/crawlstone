using Flint.Features.Fetching;

namespace Flint.Features.Content;

public interface IContentReader
{
    /// <summary>Makes the asked parts of a fetched body; a failure is a FlintException.</summary>
    Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken);
}
