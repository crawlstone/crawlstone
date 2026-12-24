namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>Record this page as failed: scraping it threw what nobody expected, on every try.</summary>
public sealed record AbandonJobPage(Guid JobId, Guid PageId);
