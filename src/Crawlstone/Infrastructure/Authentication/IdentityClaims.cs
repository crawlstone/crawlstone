using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Infrastructure.Authentication;

// The id token claims Crawlstone reads, under their own names (no inbound mapping)
public static class IdentityClaims
{
    public const string SubjectId = "sub";

    public const string Name = "name";

    // One claim per group; Authentik puts them into the profile scope
    public const string Groups = "groups";
}
