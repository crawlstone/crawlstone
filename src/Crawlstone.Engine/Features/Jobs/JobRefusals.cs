using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Jobs;

internal static class JobRefusals
{
    /// <summary>`invalid_request` for one field.</summary>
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
