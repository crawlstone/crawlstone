using Crawlstone.Engine.Common.Options;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Map;

// What a map may ask for; the refusal names every field that breaks a rule
internal static class MapRequestRules
{
    public const int MaxLimit = 100_000;

    private static readonly MapRequestValidator Validator = new();

    public static void Check(MapRequest request)
    {
        var page = new ScrapeRequest
        {
            Url = request.Url
        };

        ScrapeRequestRules.Check(page);

        Validator.ValidateOrRefuse(request);
    }
}
