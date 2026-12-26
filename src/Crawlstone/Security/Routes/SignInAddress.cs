using Microsoft.AspNetCore.WebUtilities;

namespace Crawlstone.Security.Routes;

/// <summary>
/// The addresses of the sign-in that remember where the browser wanted to go.
/// </summary>
public static class SignInAddress
{
    public const string ReturnUrl = "returnUrl";

    public static string For(string? returnUrl) => With(AnonymousRoutes.SignIn, returnUrl);

    public static string ForProvider(string? returnUrl) => With(AnonymousRoutes.SignInProvider, returnUrl);

    private static string With(string route, string? returnUrl) =>
        LocalUrls.LocalOrHome(returnUrl) is var local && local != LocalUrls.Home
            ? QueryHelpers.AddQueryString(route, ReturnUrl, local)
            : route;
}
