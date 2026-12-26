namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Records a page as failed, after every try to scrape it threw what nobody expected.
/// </summary>
/// <param name="JobId">The job of the page.</param>
/// <param name="PageId">The page to record as failed.</param>
public sealed record AbandonJobPage(Guid JobId, Guid PageId);
