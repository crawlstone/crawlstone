namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// What a scrape tells whoever started it when a language model is still to read the page, in this order and once each.
/// Without such a format it tells nothing, and a scrape that was given up can still be on its way to the first.
/// </summary>
public interface IScrapeSteps
{
    /// <summary>
    /// Ends the wait for a model, not one that has begun: whoever waits is to be scraped again later. A page whose
    /// actions ran is kept as it is, since it can't be.
    /// </summary>
    CancellationToken Stopping { get; }

    /// <summary>
    /// The page is read, its files are saved, and nothing more is asked of its site. Give back all that another page
    /// needs: the wait for a model can be long.
    /// </summary>
    ValueTask LeaveSiteAsync();

    /// <summary>The page has its place at the model.</summary>
    void BeginModel();
}
