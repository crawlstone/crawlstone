using Crawlstone.Engine.Infrastructure.Authorization;

namespace Crawlstone.Infrastructure.Authorization;

public static class SignInPolicies
{
    // Signed in and a member of the required Authentik group
    public const string Dashboard = "Dashboard";
}
