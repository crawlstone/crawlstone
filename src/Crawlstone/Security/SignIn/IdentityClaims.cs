using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Security.SignIn;

// The id token claims Crawlstone reads, under their own names (no inbound mapping)
public static class IdentityClaims
{
    public const string SubjectId = "sub";

    public const string Name = "name";

    // One claim per group; the default of IdentityProviderOptions.GroupsClaim
    public const string Groups = "groups";
}
