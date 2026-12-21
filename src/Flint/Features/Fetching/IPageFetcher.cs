namespace Flint.Features.Fetching;

public interface IPageFetcher
{
    /// <summary>Fetches one page within the request's timeout; without any page it throws a `FlintException`.</summary>
    Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken);
}
