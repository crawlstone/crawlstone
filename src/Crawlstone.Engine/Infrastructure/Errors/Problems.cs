using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// Builds the native API's problem+json, with <c>code</c>, <c>requestId</c> and <c>errors</c>.
/// </summary>
public static class Problems
{
    private const string CodeKey = "code";

    // Where Wolverine names what it could not read, such as `limit`
    private const string ParameterKey = "parameter";

    // A plain `curl -d` sends a form's content type
    private const string OtherContentType =
        "The request body must be JSON, sent with the header `Content-Type: application/json`.";

    public static ProblemDetails Of(CrawlstoneError error)
    {
        var mapping = ErrorCatalog.Of(error.Code);

        var problem = new ProblemDetails
        {
            Type = ErrorCatalog.TypeOf(error.Code),
            Title = mapping.Title,
            Status = mapping.NativeStatus,
            Detail = error.Message
        };

        problem.Extensions[CodeKey] = mapping.Code;
        if (error.Details is { } details) problem.Extensions["errors"] = details;

        return problem;
    }

    /// <summary>
    /// Gives every problem the request id, and one the framework wrote for a bare status its code as well.
    /// </summary>
    public static void Complete(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Extensions["requestId"] = context.HttpContext.RequestId;

        if (problem.Extensions.ContainsKey(CodeKey)) return;

        var status = context.HttpContext.Response.StatusCode;

        // What the framework says about a failure may quote an exception
        problem.Detail = SentenceOf(problem, context.HttpContext);

        if (ErrorCatalog.ForStatus(status) is not { } code) return;

        var mapping = ErrorCatalog.Of(code);
        problem.Type = ErrorCatalog.TypeOf(code);
        problem.Title = mapping.Title;
        problem.Extensions[CodeKey] = mapping.Code;
    }

    // A tab whose session has ended gets a problem as well, and knows nothing of keys
    private static string SentenceOf(ProblemDetails problem, HttpContext context) =>
        context.Response.StatusCode switch
        {
            401 when !ApiRoutes.IsApi(context.Request) => "You are not signed in, or your session has ended.",
            403 when !ApiRoutes.IsApi(context.Request) => "You may not do that.",
            // Never the value itself: a caller may have put a secret in the wrong place
            400 when problem.Extensions.TryGetValue(ParameterKey, out var name) =>
                $"The value of `{name}` can't be read.",
            400 => "The request cannot be read.",
            401 => "The API key is missing or not valid. Send it with the header `Authorization: Bearer <key>`.",
            403 => "This API key may not do that.",
            404 => "There is nothing at this address.",
            405 => "This address does not take this method.",
            408 => "The request took too long.",
            413 => "The request body is too large.",
            415 => OtherContentType,
            429 => "This API key has used up its requests for now. The header `Retry-After` says when to try again.",
            >= 500 => "Something went wrong in Crawlstone.",
            _ => "The request was refused."
        };
}
