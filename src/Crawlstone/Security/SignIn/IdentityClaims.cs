using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Security.SignIn;

/// <summary>
/// The ID token claims Crawlstone reads, under their own names.
/// </summary>
public static class IdentityClaims
{
    public const string SubjectId = "sub";

    public const string Name = "name";

    /// <summary>
    /// One claim per group, the default of <see cref="Options.IdentityProviderOptions.GroupsClaim"/>.
    /// </summary>
    public const string Groups = "groups";
}
