namespace Crawlstone.Engine.Jobs.ValueObjects;

/// <summary>
/// Where a job was started, and what its status tells the caller about the start.
/// </summary>
public sealed record JobOrigin(JobFacade Facade, IReadOnlyList<string> Warnings);
