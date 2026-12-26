using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Security.SignIn;

/// <summary>
/// The authentication schemes of the dashboard, beside those of the API.
/// </summary>
public static class SignInSchemes
{
    /// <summary>
    /// The default: the key on an API path, the sign-in everywhere else, never both.
    /// </summary>
    public const string Caller = "Crawlstone.Caller";

    /// <summary>
    /// The session cookie.
    /// </summary>
    public const string Session = "Crawlstone.Session";

    /// <summary>
    /// The provider's authorization code flow with PKCE.
    /// </summary>
    public const string IdentityProvider = "Crawlstone.IdentityProvider";

    /// <summary>
    /// The provider for a page, a 401 for every other request.
    /// </summary>
    public const string Challenge = "Crawlstone.Challenge";

    /// <summary>
    /// The fake admin of a Development host without a provider.
    /// </summary>
    public const string Development = "Crawlstone.Development";
}
