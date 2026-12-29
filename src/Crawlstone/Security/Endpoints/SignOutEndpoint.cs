using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Security.Options;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Crawlstone.Security.Endpoints;

public static class SignOutEndpoint
{
    /// <summary>
    /// Ends the session here and at the provider; the cookie's events end the account's others.
    /// </summary>
    // A POST with the antiforgery token, so no other site signs anyone out
    public static async Task<IResult> PostAsync(
        HttpContext context, IAntiforgery antiforgery, IAuthenticationSchemeProvider schemes,
        IOptionsMonitor<IdentityProviderOptions> provider)
    {
        if (!await antiforgery.IsRequestValidAsync(context)) return TypedResults.BadRequest();

        var session = await schemes.GetSchemeAsync(SignInSchemes.Session);
        if (session is null) return TypedResults.LocalRedirect(LocalUrls.Home);

        var properties = new AuthenticationProperties
        {
            RedirectUri = LocalUrls.Home
        };

        // The provider knows nothing of the local admin
        string[] signedInTo = context.User.IsLocalAdmin || !provider.CurrentValue.HasProvider
            ? [SignInSchemes.Session]
            : [SignInSchemes.Session, SignInSchemes.IdentityProvider];

        return TypedResults.SignOut(properties, signedInTo);
    }
}
