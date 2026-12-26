using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace Crawlstone.Security.Endpoints;

public static class SignInProviderEndpoint
{
    /// <summary>
    /// Sends the browser to the identity provider, or to the sign-in where there is none.
    /// </summary>
    public static IResult Get(SignInSteps steps, [FromQuery(Name = SignInAddress.ReturnUrl)] string? returnUrl)
    {
        if (!steps.HasProvider) return TypedResults.LocalRedirect(AnonymousRoutes.SignIn);

        var properties = new AuthenticationProperties
        {
            RedirectUri = LocalUrls.LocalOrHome(returnUrl)
        };

        return TypedResults.Challenge(properties, [SignInSchemes.IdentityProvider]);
    }
}
