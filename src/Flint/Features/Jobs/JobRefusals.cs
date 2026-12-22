using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs;

internal static class JobRefusals
{
    /// <summary>`invalid_request` for one field.</summary>
    public static FlintException Of(string field, string problem)
    {
        var details = new Dictionary<string, string[]>
        {
            [field] = [problem]
        };

        var error = new FlintError(ErrorCode.InvalidRequest, problem)
        {
            Details = details
        };

        return new FlintException(error);
    }
}
