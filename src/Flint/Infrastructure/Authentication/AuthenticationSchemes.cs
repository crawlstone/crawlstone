namespace Flint.Infrastructure.Authentication;

public static class AuthenticationSchemes
{
    // The session cookie
    public const string Session = "Flint.Session";

    // Authentik's authorization code flow with PKCE
    public const string IdentityProvider = "Flint.IdentityProvider";

    // Authentik for a page, the session's 401 for every other request
    public const string Challenge = "Flint.Challenge";

    // The fake admin of a Development host without Authentik
    public const string Development = "Flint.Development";
}
