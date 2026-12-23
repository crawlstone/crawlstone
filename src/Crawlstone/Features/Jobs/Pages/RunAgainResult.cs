namespace Crawlstone.Features.Jobs.Pages;

/// <summary>The new job, or why none started.</summary>
public sealed record RunAgainResult(Guid? JobId, string? Problem);
