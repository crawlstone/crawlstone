using Crawlstone.Engine.Infrastructure.Security.Authorization;

namespace Crawlstone.Security.SignIn;

public static class SignInPolicies
{
    /// <summary>
    /// Signed in as the local admin or as a member of the required group.
    /// </summary>
    public const string Dashboard = "Dashboard";
}
