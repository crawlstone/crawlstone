using Crawlstone.Engine.Infrastructure.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace Crawlstone.Infrastructure.Authentication;

public static class SignOutEndpoint
{
    // Ends the session here and at Authentik; a POST with the antiforgery token, so no other site signs anyone out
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
