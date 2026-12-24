namespace Crawlstone.Engine.Features.Activity;

/// <summary>A job that runs, with how far it is.</summary>
public sealed record RunningJob(Guid Id, RequestKind Kind, string? Host, int Done, int Total);
