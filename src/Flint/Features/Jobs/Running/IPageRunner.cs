namespace Flint.Features.Jobs.Running;

public interface IPageRunner
{
    /// <summary>
    /// Scrapes the page and records what became of it. Throws only what nobody expected, or when the token is
    /// cancelled; both leave the page as it was.
    /// </summary>
    Task RunAsync(ScrapeJobPage message, CancellationToken cancellationToken);
}
