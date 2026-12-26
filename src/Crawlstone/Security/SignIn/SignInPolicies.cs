using Crawlstone.Engine.Infrastructure.Authorization;

namespace Crawlstone.Security.SignIn;

public static class SignInPolicies
{
    /// <summary>
    /// Signed in and a member of the required group.
    /// </summary>
    public const string Dashboard = "Dashboard";
}
