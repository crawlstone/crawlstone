namespace Crawlstone.Infrastructure.Authentication;

public static class AuthenticationSchemes
{
    // The default: the key on an API path, the sign-in everywhere else, never both
    public const string Caller = "Crawlstone.Caller";

    // A key in a header; Features/ApiKeys holds its handler
    public const string ApiKey = "Crawlstone.ApiKey";

    // The session cookie
    public const string Session = "Crawlstone.Session";

    // Authentik's authorization code flow with PKCE
    public const string IdentityProvider = "Crawlstone.IdentityProvider";

    // Authentik for a page, a 401 for every other request
    public const string Challenge = "Crawlstone.Challenge";

    // The fake admin of a Development host without Authentik
    public const string Development = "Crawlstone.Development";
}
