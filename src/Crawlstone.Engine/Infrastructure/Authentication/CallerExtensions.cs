using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Infrastructure.Authentication;

public static class CallerExtensions
{
    extension(ClaimsPrincipal user)
    {
        // Null for a person
        public PresentedKey? Key => user.Identities
            .OfType<ApiKeyIdentity>()
            .FirstOrDefault()?
            .Key;

        /// <summary>Who asks, for the services: the request's key or the signed-in person.</summary>
        public Caller Caller =>
            user.Key is { } key
                ? new Caller(CallerKind.ApiKey, key.Id, key.Name)
                : new Caller(CallerKind.User, null, user.Identity?.Name ?? "Unknown");
    }
}
