namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>An API key to filter the jobs by.</summary>
public sealed record JobKey(Guid Id, string Name);
