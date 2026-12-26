namespace Crawlstone.Engine.Infrastructure.Callers;

/// <summary>
/// Who asked for the work.
/// </summary>
/// <param name="Kind">Whether an API key, a dashboard user or a job asked.</param>
/// <param name="KeyId">The id of the API key that asked or started the job, <c>null</c> without one.</param>
/// <param name="Name">The name of who asked or started the job, as it is logged.</param>
public sealed record Caller(CallerKind Kind, Guid? KeyId, string Name);
