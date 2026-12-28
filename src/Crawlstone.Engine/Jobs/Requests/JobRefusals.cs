using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Jobs.Requests;

internal static class JobRefusals
{
    // `invalid_request` for one field
    public static CrawlstoneException Of(string field, string problem)
    {
        var details = new Dictionary<string, string[]>
        {
            [field] = [problem]
        };

        var error = new CrawlstoneError(ErrorCode.InvalidRequest, problem)
        {
            Details = details
        };

        return new CrawlstoneException(error);
    }
}
