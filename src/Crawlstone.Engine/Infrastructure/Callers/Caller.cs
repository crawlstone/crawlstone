namespace Crawlstone.Engine.Infrastructure.Callers;

/// <summary>Who asked for the work: an API key (with its id), a dashboard user or a job.</summary>
public sealed record Caller(CallerKind Kind, Guid? KeyId, string Name);
