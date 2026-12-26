namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The answer to a search.
/// </summary>
/// <param name="Success">Always <c>true</c>, since a failure has another shape.</param>
/// <param name="Id">Unique identifier of this answer.</param>
/// <param name="Data">The hits.</param>
/// <param name="CreditsUsed">One credit for the search and one for each page scraped.</param>
/// <param name="Warning">What the caller should know about the search, <c>null</c> when nothing.</param>
public sealed record CompatSearchResponse(
    bool Success, Guid Id, CompatSearchData Data, int CreditsUsed, string? Warning);
