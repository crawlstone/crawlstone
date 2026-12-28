using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// The only writer of an error under <c>/v2</c>, whoever refused the request.
/// </summary>
public static class CompatErrors
{
    public static bool IsCompat(HttpRequest request) => request.Path.StartsWithSegments(ApiRoutes.Compat);

    public static Task WriteAsync(HttpContext context, CrawlstoneError error, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = ErrorCatalog.CompatStatusOf(error);

        return WriteBodyAsync(context, error, cancellationToken);
    }

    /// <summary>
    /// Writes the body of an answer that has a status alone, and keeps the status.
    /// </summary>
    public static Task WriteBareAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var status = context.Response.StatusCode;
        var error = new CrawlstoneError(CodeOf(status), SentenceOf(status));

        return WriteBodyAsync(context, error, cancellationToken);
    }

    private static Task WriteBodyAsync(HttpContext context, CrawlstoneError error, CancellationToken cancellationToken)
    {
        var body = new CompatErrorBody(
            Error: error.Message,
            Code: ErrorCatalog.Of(error.Code).CompatCode,
            Details: DetailsOf(error)
        );

        return context.Response.WriteAsJsonAsync(body, CrawlstoneJson.Options, cancellationToken);
    }

    private static IReadOnlyList<CompatErrorDetail> DetailsOf(CrawlstoneError error) =>
        error.Details is { } details
            ? [.. details.SelectMany(field => field.Value.Select(message => new CompatErrorDetail(field.Key, message)))]
            : [];

    // Every status needs a code, also one the catalog has no row for
    private static ErrorCode CodeOf(int status) =>
        ErrorCatalog.ForStatus(status)
        ?? (status >= StatusCodes.Status500InternalServerError
            ? ErrorCode.Internal
            : ErrorCode.InvalidRequest);

    private static string SentenceOf(int status) =>
        status switch
        {
            401 => "Unauthorized: the API key is missing or not valid.",
            402 => "Payment is required.",
            403 => "This API key may not do that.",
            404 => "Crawlstone does not support this endpoint",
            405 => "This endpoint does not take this method.",
            408 => "The request took too long.",
            413 => "The request body is too large.",
            415 => "The request body must be JSON.",
            429 => "Rate limit exceeded. Try again later.",
            >= 500 => "Something went wrong in Crawlstone.",
            _ => "The request cannot be read."
        };
}
