using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Activity.Log;

/// <summary>
/// The record of a request that still runs; the feature that serves it adds what it learns.
/// </summary>
public sealed class RequestEntry(Guid id, DateTimeOffset at)
{
    // Larger options, a long schema or script for example, are left out as a whole: half of a JSON is none
    private const int MaxOptionsLength = 16 * 1_024;

    private const int MaxWarnings = 20;

    private string? _host;

    private string? _target;

    private string? _options;

    private CrawlstoneError? _error;

    private RequestFetch? _fetch;

    private ModelUsage? _tokens;

    private RequestOutcome? _outcome;

    private bool _hasStartedJob;

    private IReadOnlyList<string> _warnings = [];

    public Guid Id { get; } = id;

    /// <summary>
    /// Counts what the request moves through proxies.
    /// </summary>
    public ProxyTraffic Traffic { get; init; } = new();

    /// <summary>
    /// Notes the URL and the options asked for.
    /// The caller must have taken every secret out of <c>options</c>.
    /// </summary>
    public void Describe(Uri url, string options)
    {
        _host = LoggedText.HostOf(url);
        _target = LoggedText.Of(url);
        Keep(options);
    }

    /// <summary>
    /// Notes the query and the options of a search.
    /// The caller must have taken every secret out of <c>options</c>.
    /// </summary>
    public void DescribeSearch(string? query, string options)
    {
        _host = null;
        _target = query is null
            ? null
            : LoggedText.Of(query);

        Keep(options);
    }

    /// <summary>
    /// Notes the name and the options of a file the caller sent, <c>null</c> for a name that is not to be kept.
    /// The caller must have taken every secret out of <c>options</c>.
    /// </summary>
    public void DescribeFile(string? name, string options) => DescribeSearch(name, options);

    public void Fetched(RequestFetch fetch) => _fetch = fetch;

    public void Used(ModelUsage tokens) => _tokens = tokens;

    public void Succeed(IReadOnlyList<string> warnings)
    {
        _outcome = RequestOutcome.Succeeded;
        _warnings = [.. warnings.Take(MaxWarnings).Select(LoggedText.Of)];
    }

    /// <summary>
    /// Ends the entry of a request whose work goes on in a job.
    /// </summary>
    public void StartJob()
    {
        Succeed([]);
        _hasStartedJob = true;
    }

    public void Fail(Exception exception)
    {
        if (exception is OperationCanceledException) Cancel();
        else Fail((exception as CrawlstoneException)?.Error ?? InternalError());

        if (FindFetch(exception) is { Attempts: var attempts })
            _fetch ??= new RequestFetch(null, null, null, attempts);
    }

    // The scraper answers a timeout in words of its own, with the fetch that ran into it as the cause
    private static FetchException? FindFetch(Exception? exception) =>
        exception switch
        {
            null => null,
            FetchException fetch => fetch,
            _ => FindFetch(exception.InnerException)
        };

    /// <summary>
    /// Ends the entry by the answer's status, for a failure that never reached the feature or came after it.
    /// </summary>
    public void Answered(int status)
    {
        if (_outcome is RequestOutcome.Failed) return;

        if (status is StatusCodes.Status499ClientClosedRequest) Cancel();
        else if (status >= StatusCodes.Status400BadRequest) Fail(ErrorOf(status));
        else _outcome ??= RequestOutcome.Succeeded;
    }

    public RequestRecord ToRecord(RequestKind kind, Caller caller, TimeSpan duration) =>
        new()
        {
            Id = Id,
            Kind = kind,
            At = at,
            DurationMs = (long)duration.TotalMilliseconds,
            Outcome = _outcome ?? RequestOutcome.Cancelled,
            HasStartedJob = _hasStartedJob && _outcome is RequestOutcome.Succeeded,
            CallerKind = caller.Kind,
            KeyId = caller.KeyId,
            CallerName = LoggedText.Of(caller.Name),
            Host = _host,
            Target = _target,
            Options = _options,
            ErrorCode = _error is null ? null : ErrorCatalog.Of(_error.Code).Code,
            ErrorMessage = _error is null ? null : LoggedText.Of(MessageOf(_error)),
            Fetch = _fetch is null ? null : Cleaned(_fetch),
            Tokens = _tokens,
            ProxyBytes = Traffic.Bytes is > 0 and var bytes ? bytes : null,
            Warnings = _warnings
        };

    private void Keep(string options)
    {
        var redacted = LoggedText.WithoutSecrets(options);
        _options = redacted.Length > MaxOptionsLength
            ? null
            : redacted;
    }

    // A reason may quote the address a rung was sent to
    private static RequestFetch Cleaned(RequestFetch fetch) =>
        fetch with
        {
            Attempts = [.. fetch.Attempts.Select(Cleaned)]
        };

    private static FetchAttempt Cleaned(FetchAttempt attempt) =>
        attempt.Reason is { } reason
            ? WithReason(attempt, LoggedText.Of(reason))
            : attempt;

    private static FetchAttempt WithReason(FetchAttempt attempt, string reason) =>
        attempt with
        {
            Reason = reason
        };

    private void Fail(CrawlstoneError error)
    {
        _error = error;
        _outcome = RequestOutcome.Failed;
    }

    private void Cancel()
    {
        _error = null;
        _outcome = RequestOutcome.Cancelled;
    }

    private static CrawlstoneError ErrorOf(int status)
    {
        var code = ErrorCatalog.ForStatus(status) ?? ErrorCode.Internal;

        return new CrawlstoneError(code, ErrorCatalog.Of(code).Title);
    }

    // The exception's own message may quote a secret, and the log of the app has it
    private static CrawlstoneError InternalError() =>
        new(ErrorCode.Internal, ErrorCatalog.Of(ErrorCode.Internal).Title);

    private static string MessageOf(CrawlstoneError error) =>
        error.Details is { Count: > 0 } details
            ? string.Join(' ', details.Select(field => $"{field.Key}: {string.Join(' ', field.Value)}"))
            : error.Message;
}
