using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Security.ValueObjects;

/// <summary>
/// How the cookies of a sign-in are protected.
/// </summary>
/// <param name="Prefix">What every cookie name starts with, <c>__Host-</c> outside Development.</param>
/// <param name="Policy">When a cookie is marked as secure.</param>
public sealed record CookieSecurity(string Prefix, CookieSecurePolicy Policy)
{
    public static CookieSecurity For(IHostEnvironment environment) =>
        // __Host- makes a browser refuse a cookie unless it is Secure and for this host alone; Development runs on http
        environment.IsDevelopment()
            ? new CookieSecurity("", CookieSecurePolicy.SameAsRequest)
            : new CookieSecurity("__Host-", CookieSecurePolicy.Always);

    public void Apply(CookieBuilder cookie, string name, SameSiteMode sameSite)
    {
        cookie.Name = $"{Prefix}{name}";
        cookie.HttpOnly = true;
        cookie.SameSite = sameSite;
        cookie.SecurePolicy = Policy;
    }
}
