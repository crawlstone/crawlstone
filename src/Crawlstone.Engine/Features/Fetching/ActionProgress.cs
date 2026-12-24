using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// How far the actions of one request came. Once the first has begun, whatever fetches the page does it for the last
/// time: a form may have been sent. The ladder, the browser and the answer to the caller all ask here.
/// </summary>
public sealed class ActionProgress
{
    // Replaced as a whole, since an action can still run while its request already fails
    private volatile Step? _step;

    public bool HasBegun => _step is not null;

    public void Begin(string action, int done, int count) => _step = new Step(action, done, count);

    public void Finish(int done, int count) => _step = new Step(null, done, count);

    /// <summary>
    /// The failure as the caller gets it: it tells what had been done, and no client takes its status for a reason to
    /// send the request again.
    /// </summary>
    public CrawlstoneException EndWith(Exception failure)
    {
        var error = (failure as CrawlstoneException)?.Error
            ?? new CrawlstoneError(ErrorCode.Internal, "The request failed unexpectedly.");

        var told = error with
        {
            Code = IsSentAgain(error) ? ErrorCode.Unprocessable : error.Code,
            Message = $"{error.Message}{Story(error.Message)}",
            RetryAfter = null
        };

        var final = new CrawlstoneException(told, failure);

        return AttemptsOf(failure) is { } attempts
            ? new FetchException(final, attempts)
            : final;
    }

    // As Firecrawl's SDK does by itself, and most clients with a policy for retries
    private static bool IsSentAgain(CrawlstoneError error) =>
        ErrorCatalog.CompatStatusOf(error)
            is StatusCodes.Status408RequestTimeout or StatusCodes.Status409Conflict
            or StatusCodes.Status429TooManyRequests or >= StatusCodes.Status500InternalServerError;

    private string Story(string message)
    {
        if (_step is not { } step) return "";

        var end = message.EndsWith('.') ? "" : ".";
        var during = step.Action is { } action && !message.StartsWith(action, StringComparison.Ordinal)
            ? $" It happened during {action}."
            : "";

        return step.Done == 0
            ? $"{end}{during}"
            : $"{end}{during} {step.Done} of {step.Count} actions had run.";
    }

    private static IReadOnlyList<FetchAttempt>? AttemptsOf(Exception failure) =>
        (failure as FetchException ?? failure.InnerException as FetchException)?.Attempts;

    private sealed record Step(string? Action, int Done, int Count);
}
