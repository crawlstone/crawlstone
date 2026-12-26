namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// The new job, or why none started.
/// </summary>
/// <param name="JobId">The new job, <c>null</c> when none started.</param>
/// <param name="Problem">Why none started, <c>null</c> when one did.</param>
public sealed record RunAgainResult(Guid? JobId, string? Problem);
