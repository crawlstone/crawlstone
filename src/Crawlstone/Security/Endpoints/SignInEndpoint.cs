using Crawlstone.Components.Pages;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Security.Endpoints;

public static class SignInEndpoint
{
    /// <summary>
    /// Asks for the password; with a provider alone the browser goes straight on to it.
    /// </summary>
    public static async Task<IResult> GetAsync(
        HttpContext context, SignInSteps steps, DashboardAccounts accounts,
        [FromQuery(Name = SignInAddress.ReturnUrl)] string? returnUrl)
    {
        if (context.User.Identity is { IsAuthenticated: true })
            return TypedResults.LocalRedirect(LocalUrls.LocalOrHome(returnUrl));

        if (await steps.IsSetupOpenAsync(context.RequestAborted))
            return TypedResults.LocalRedirect(AnonymousRoutes.Setup);

        var admin = await accounts.FindAsync(DashboardAccount.AdminId, context.RequestAborted);

        return admin is null && steps.HasProvider
            ? TypedResults.LocalRedirect(SignInAddress.ForProvider(returnUrl))
            : Document(steps, returnUrl, name: null, StatusCodes.Status200OK);
    }

    /// <summary>
    /// Checks the local admin's password, then starts the session or asks for the code.
    /// </summary>
    public static async Task<IResult> PostAsync(
        HttpContext context, IAntiforgery antiforgery, SignInSteps steps, DashboardAccounts accounts)
    {
        // Also when somebody signed in with another tab since this one opened
        if (!await antiforgery.IsRequestValidAsync(context)) return TypedResults.LocalRedirect(AnonymousRoutes.SignIn);

        var fields = await context.Request.ReadFormAsync(context.RequestAborted);
        var name = fields[SignInDocument.NameField].ToString();
        var password = fields[SignInDocument.PasswordField].ToString();
        var returnUrl = fields[SignInAddress.ReturnUrl].ToString();

        var admin = await accounts.CheckPasswordAsync(name, password, context.RequestAborted);
        if (admin is null) return Document(steps, returnUrl, name, StatusCodes.Status401Unauthorized);

        var next = await steps.EnterAsync(context, admin, returnUrl);
        return TypedResults.LocalRedirect(next);
    }

    // With a name it is the answer to a wrong password
    private static RazorComponentResult<SignInDocument> Document(
        SignInSteps steps, string? returnUrl, string? name, int statusCode)
    {
        var parameters = new Dictionary<string, object?>
        {
            [nameof(SignInDocument.Name)] = name,
            [nameof(SignInDocument.ReturnUrl)] = LocalUrls.LocalOrHome(returnUrl),
            [nameof(SignInDocument.HasProvider)] = steps.HasProvider
        };

        return new RazorComponentResult<SignInDocument>(parameters)
        {
            StatusCode = statusCode
        };
    }
}
