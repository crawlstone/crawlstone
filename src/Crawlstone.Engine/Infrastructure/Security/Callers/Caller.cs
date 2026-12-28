namespace Crawlstone.Engine.Infrastructure.Security.Callers;

/// <summary>
/// Who asked for the work.
/// </summary>
/// <param name="Kind">Whether an API key, a dashboard user or a job asked.</param>
/// <param name="KeyId">The id of the API key that asked or started the job, <c>null</c> without one.</param>
/// <param name="Name">The name of who asked or started the job, as it is logged.</param>
/// <param name="JobId">The job whose page is scraped, <c>null</c> outside jobs.</param>
/// <param name="PageId">The page of that job, the same when it runs again; <c>null</c> outside jobs.</param>
public sealed record Caller(CallerKind Kind, Guid? KeyId, string Name, Guid? JobId = null, Guid? PageId = null);
