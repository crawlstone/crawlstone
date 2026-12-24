namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatSearchResponse(
    bool Success, Guid Id, CompatSearchData Data, int CreditsUsed, string? Warning);
