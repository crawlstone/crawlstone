using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Scrape.Requests;

// What a request may ask for; the refusal names every field that breaks a rule
internal static class ScrapeRequestRules
{
    private static readonly ScrapeRequestValidator Validator = new();

    public static void Check(ScrapeRequest request)
    {
        // An address Crawlstone never visits is no typo in a field
        if (request.File is null
            && request.Url is { IsAbsoluteUri: true, HasReadableHost: true }
            && !TargetUrl.IsWeb(request.Url))
            throw new CrawlstoneException(new CrawlstoneError(
                ErrorCode.BlockedAddress, "Only http and https addresses can be scraped."));

        Validator.ValidateOrRefuse(request);
    }
}
