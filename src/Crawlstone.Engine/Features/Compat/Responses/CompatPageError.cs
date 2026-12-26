namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// A page of a job that could not be fetched.
/// </summary>
/// <param name="Id">Unique identifier of the page in the job.</param>
/// <param name="Timestamp">When the page was fetched, <c>null</c> when it never was.</param>
/// <param name="Url">The address of the page.</param>
/// <param name="Code">The error code under Firecrawl's name, <c>null</c> when there is none.</param>
/// <param name="Error">What went wrong, in words.</param>
public sealed record CompatPageError(
    Guid Id,
    DateTime? Timestamp,
    string Url,
    string? Code,
    string Error
);
