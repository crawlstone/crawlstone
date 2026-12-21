namespace Flint.Infrastructure.Authentication;

public static class AuthenticationSchemes
{
    // The default: the key on an API path, the sign-in everywhere else, never both
    public const string Caller = "Flint.Caller";

    // A key in a header; Features/ApiKeys holds its handler
    public const string ApiKey = "Flint.ApiKey";

    // The session cookie
    public const string Session = "Flint.Session";

    // Authentik's authorization code flow with PKCE
    public const string IdentityProvider = "Flint.IdentityProvider";

    // Authentik for a page, a 401 for every other request
    public const string Challenge = "Flint.Challenge";

    // The fake admin of a Development host without Authentik
    public const string Development = "Flint.Development";
}
