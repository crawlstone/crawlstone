using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Infrastructure.Authentication;

// `__Host-` makes a browser refuse a cookie unless it is Secure and for this host alone; Development runs over http
public sealed record CookieSecurity(string Prefix, CookieSecurePolicy Policy)
{
    public static CookieSecurity For(IHostEnvironment environment) =>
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
