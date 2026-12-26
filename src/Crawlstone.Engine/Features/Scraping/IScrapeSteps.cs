namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// What a scrape tells its starter when a language model has to read the page: each step once, in order.
/// A scrape that was given up can still be on its way to the first step.
/// </summary>
public interface IScrapeSteps
{
    /// <summary>
    /// Ends the wait for a model, not a read that has begun; whoever waits is to scrape the page again later.
    /// A page whose actions ran is kept as it is, since they can't run again.
    /// </summary>
    CancellationToken Stopping { get; }

    /// <summary>
    /// Tells that the page is read, its files are saved and nothing more is asked of its site.
    /// Give back all that another page needs, since the wait for a model can be long.
    /// </summary>
    ValueTask LeaveSiteAsync();

    /// <summary>
    /// Tells that the page has its place at the model.
    /// </summary>
    void BeginModel();
}
