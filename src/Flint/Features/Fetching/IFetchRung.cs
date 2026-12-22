namespace Flint.Features.Fetching;

/// <summary>One way to get a page. It throws a `FlintException` when it brings none back.</summary>
internal interface IFetchRung
{
    Task<FetchedPage> FetchAsync(FetchRequest request, Egress egress, CancellationToken cancellationToken);
}
