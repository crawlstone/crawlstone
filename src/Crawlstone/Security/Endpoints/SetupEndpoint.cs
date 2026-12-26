using Crawlstone.Components.Pages;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Forms;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Crawlstone.Security.Endpoints;

public static class SetupEndpoint
{
    /// <summary>
    /// Asks the first visitor for the local admin; later ones go to the sign-in.
    /// </summary>
    public static async Task<IResult> GetAsync(SignInSteps steps, CancellationToken cancellationToken) =>
        await steps.IsSetupOpenAsync(cancellationToken)
            ? Document(new SetupForm(), new ValidationResult(), StatusCodes.Status200OK)
            : TypedResults.LocalRedirect(AnonymousRoutes.SignIn);

    /// <summary>
    /// Creates the local admin and signs them in.
    /// </summary>
    public static async Task<IResult> PostAsync(
        HttpContext context, IAntiforgery antiforgery, SignInSteps steps, DashboardAccounts accounts)
    {
        if (!await antiforgery.IsRequestValidAsync(context)) return TypedResults.LocalRedirect(AnonymousRoutes.Setup);
        if (!await steps.IsSetupOpenAsync(context.RequestAborted))
            return TypedResults.LocalRedirect(AnonymousRoutes.SignIn);

        var form = await ReadAsync(context.Request);
        var checkedForm = new SetupFormValidator().Validate(form);
        if (!checkedForm.IsValid) return Document(form, checkedForm, StatusCodes.Status400BadRequest);

        // Somebody else may have come first in the meantime
        var admin = await accounts.CreateAdminAsync(form.Name!, form.Password!, context.RequestAborted);
        if (admin is null) return TypedResults.LocalRedirect(AnonymousRoutes.SignIn);

        var next = await steps.EnterAsync(context, admin, LocalUrls.Home);
        return TypedResults.LocalRedirect(next);
    }

    private static async Task<SetupForm> ReadAsync(HttpRequest request)
    {
        var fields = await request.ReadFormAsync();

        return new SetupForm
        {
            Name = fields[nameof(SetupForm.Name)],
            Password = fields[nameof(SetupForm.Password)],
            Repeated = fields[nameof(SetupForm.Repeated)]
        };
    }

    private static RazorComponentResult<SetupDocument> Document(SetupForm form, ValidationResult result, int statusCode)
    {
        var parameters = new Dictionary<string, object?>
        {
            [nameof(SetupDocument.Name)] = form.Name,
            [nameof(SetupDocument.Errors)] = result.ToDictionary()
        };

        return new RazorComponentResult<SetupDocument>(parameters)
        {
            StatusCode = statusCode
        };
    }
}
