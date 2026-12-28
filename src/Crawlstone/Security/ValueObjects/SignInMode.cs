using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Security.ValueObjects;

public enum SignInMode
{
    IdentityProvider,
    /// <summary>
    /// A fake admin signs every request in, on a developer's machine.
    /// </summary>
    Development
}
