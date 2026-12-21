using Flint.Infrastructure.Http;
using Microsoft.AspNetCore.Mvc;

namespace Flint.Infrastructure.Errors;

/// <summary>The native API's problem+json, with `code`, `requestId` and `errors`.</summary>
public static class Problems
{
    private const string CodeKey = "code";

    public static ProblemDetails Of(FlintError error)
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

    // Gives every problem the request id, and one the framework wrote for a bare status its code as well
    public static void Complete(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Extensions["requestId"] = context.HttpContext.RequestId;

        if (problem.Extensions.ContainsKey(CodeKey)) return;

        // What the framework says about a failure may quote an exception
        problem.Detail = null;

        if (ErrorCatalog.ForStatus(context.HttpContext.Response.StatusCode) is not { } code) return;

        var mapping = ErrorCatalog.Of(code);
        problem.Type = ErrorCatalog.TypeOf(code);
        problem.Title = mapping.Title;
        problem.Extensions[CodeKey] = mapping.Code;
    }
}
