namespace Crawlstone.Features.Jobs.Pages;

/// <summary>An API key to filter the jobs by.</summary>
public sealed record JobKey(Guid Id, string Name);
