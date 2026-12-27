using Crawlstone.Accounts.SecondFactor;
using Crawlstone.Accounts.SignIn;
using Crawlstone.Accounts.Storage;
using Crawlstone.Components.Pages;
using Crawlstone.Security.Routes;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Crawlstone.Accounts.Endpoints;

public static class SignInCodeEndpoint
{
    /// <summary>
    /// Asks for the code of whoever passed the first step; anybody else starts over.
    /// </summary>
    public static async Task<IResult> GetAsync(HttpContext context, SignInSteps steps) =>
        await steps.FindPendingAsync(context) is null
            ? TypedResults.LocalRedirect(AnonymousRoutes.SignIn)
            : Document(problem: null, StatusCodes.Status200OK);

    /// <summary>
    /// Starts the session given a code of the authenticator app or a recovery code.
    /// </summary>
    public static async Task<IResult> PostAsync(
        HttpContext context, IAntiforgery antiforgery, SignInSteps steps, DashboardAccounts accounts)
    {
        if (!await antiforgery.IsRequestValidAsync(context))
            return TypedResults.LocalRedirect(AnonymousRoutes.SignInCode);

        var pending = await steps.FindPendingAsync(context);
        if (pending is null) return TypedResults.LocalRedirect(AnonymousRoutes.SignIn);

        var fields = await context.Request.ReadFormAsync(context.RequestAborted);
        var code = fields[SignInCodeDocument.CodeField].ToString();
        var outcome = await accounts.CheckCodeAsync(code, context.RequestAborted);
        if (outcome is not CodeOutcome.Right) return Document(outcome.Problem, StatusCodes.Status401Unauthorized);

        var next = await steps.FinishAsync(context, pending);
        return TypedResults.LocalRedirect(next);
    }

    private static RazorComponentResult<SignInCodeDocument> Document(string? problem, int statusCode)
    {
        var parameters = new Dictionary<string, object?>
        {
            [nameof(SignInCodeDocument.Problem)] = problem
        };

        return new RazorComponentResult<SignInCodeDocument>(parameters)
        {
            StatusCode = statusCode
        };
    }
}
