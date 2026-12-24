namespace Crawlstone.Features.Jobs.Views;

/// <summary>The new job, or why none started.</summary>
public sealed record RunAgainResult(Guid? JobId, string? Problem);
