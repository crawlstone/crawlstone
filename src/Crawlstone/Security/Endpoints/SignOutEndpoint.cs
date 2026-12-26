using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace Crawlstone.Security.Endpoints;

public static class SignOutEndpoint
{
    /// <summary>
    /// Ends the session here and at the provider.
    /// </summary>
    // A POST with the antiforgery token, so no other site signs anyone out
    public static async Task<IResult> PostAsync(
        HttpContext context, IAntiforgery antiforgery, IAuthenticationSchemeProvider schemes)
    {
        if (!await antiforgery.IsRequestValidAsync(context)) return TypedResults.BadRequest();

        var identityProvider = await schemes.GetSchemeAsync(SignInSchemes.IdentityProvider);
        if (identityProvider is null) return TypedResults.LocalRedirect(LocalUrls.Home);

        var properties = new AuthenticationProperties
        {
            RedirectUri = LocalUrls.Home
        };

        return TypedResults.SignOut(
            properties,
            [SignInSchemes.Session, SignInSchemes.IdentityProvider]
        );
    }
}
