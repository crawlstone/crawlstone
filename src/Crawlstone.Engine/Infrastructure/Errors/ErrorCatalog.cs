namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// The one place a status is chosen: each code's name on the wire and what both APIs answer.
/// </summary>
public static class ErrorCatalog
{
    private const string TypePrefix = "https://crawlstone/errors/";

    /// <summary>
    /// How both APIs answer the code.
    /// </summary>
    public static ErrorMapping Of(ErrorCode code) =>
        code switch
        {
            ErrorCode.InvalidRequest => Row("invalid_request", 400, "Invalid request"),
            ErrorCode.Unauthorized => Row("unauthorized", 401, "Unauthorized"),
            ErrorCode.Forbidden => Row("forbidden", 403, "Forbidden"),
            ErrorCode.PaymentRequired => Row("payment_required", 402, "Payment required"),
            ErrorCode.MethodNotAllowed => Row("method_not_allowed", 405, "Method not allowed"),
            ErrorCode.BlockedAddress => Row("blocked_address", 400, "Address refused"),
            ErrorCode.RobotsDenied => Row("robots_denied", 403, "Disallowed by robots.txt"),
            ErrorCode.NotFound => Row("not_found", 404, "Not found"),
            ErrorCode.Gone => Row("gone", 410, "Gone"),
            ErrorCode.NotCached => Row("not_cached", 404, "Not cached") with
            {
                CompatCode = "SCRAPE_NO_CACHED_DATA"
            },
            ErrorCode.LockdownMiss => Row("lockdown_miss", 404, "Not cached") with
            {
                CompatCode = "SCRAPE_LOCKDOWN_CACHE_MISS"
            },

            // 400 for the SDK, which retries a 409
            ErrorCode.IdempotencyConflict => Row("idempotency_conflict", 409, "Idempotency conflict") with
            {
                CompatStatus = 400
            },
            ErrorCode.Conflict => Row("conflict", 409, "Conflict"),
            ErrorCode.Timeout => Row("timeout", 408, "Timed out") with
            {
                CompatCode = "SCRAPE_TIMEOUT"
            },
            ErrorCode.TooLarge => Row("too_large", 413, "Too large"),
            ErrorCode.Unprocessable => Row("unprocessable", 422, "Unprocessable"),
            ErrorCode.UnsupportedFile => Row("unsupported_file", 422, "File type not supported") with
            {
                CompatCode = "UNSUPPORTED_FILE_TYPE"
            },
            ErrorCode.RateLimited => Row("rate_limited", 429, "Too many requests"),

            // 422 for the SDK, since its retry of a 502 repeats the whole ladder
            ErrorCode.DnsFailed => Row("dns_failed", 502, "Host not found") with
            {
                CompatStatus = 422,
                CompatCode = "SCRAPE_DNS_RESOLUTION_ERROR"
            },
            ErrorCode.ConnectionFailed => Row("connection_failed", 502, "Connection failed") with
            {
                CompatStatus = 422
            },
            ErrorCode.TlsFailed => Row("tls_failed", 502, "TLS failed") with
            {
                CompatStatus = 422,
                CompatCode = "SCRAPE_SSL_ERROR"
            },

            ErrorCode.LlmUnavailable => Row("llm_unavailable", 503, "Model unavailable"),
            ErrorCode.SearchUnavailable => Row("search_unavailable", 503, "Search unavailable"),
            ErrorCode.Unavailable => Row("unavailable", 503, "Restarting"),
            ErrorCode.Internal => Row("internal", 500, "Internal error"),
            _ => throw new ArgumentOutOfRangeException(nameof(code), code, null)
        };

    /// <summary>
    /// The <c>/v2</c> status of the error, 400 when a provider is not set up.
    /// </summary>
    public static int CompatStatusOf(CrawlstoneError error) =>
        error.NotConfigured
            ? StatusCodes.Status400BadRequest
            : Of(error.Code).CompatStatus;

    /// <summary>
    /// The <c>type</c> of the code's problem+json.
    /// </summary>
    public static string TypeOf(ErrorCode code) => TypePrefix + Of(code).Code;

    /// <summary>
    /// The code of an answer that carries a status but no <see cref="CrawlstoneError"/>, <c>null</c> for none.
    /// </summary>
    public static ErrorCode? ForStatus(int status) =>
        status switch
        {
            400 or 415 => ErrorCode.InvalidRequest,
            401 => ErrorCode.Unauthorized,
            402 => ErrorCode.PaymentRequired,
            403 => ErrorCode.Forbidden,
            404 => ErrorCode.NotFound,
            405 => ErrorCode.MethodNotAllowed,
            408 => ErrorCode.Timeout,
            413 => ErrorCode.TooLarge,
            422 => ErrorCode.Unprocessable,
            429 => ErrorCode.RateLimited,
            500 => ErrorCode.Internal,
            503 => ErrorCode.Unavailable,
            _ => null
        };

    // The compat facade answers most codes with the native status and the code in capitals
    private static ErrorMapping Row(string code, int status, string title) =>
        new(
            Code: code,
            NativeStatus: status,
            Title: title,
            CompatStatus: status,
            CompatCode: code.ToUpperInvariant());
}
