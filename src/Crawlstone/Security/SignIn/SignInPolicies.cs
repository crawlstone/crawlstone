using Crawlstone.Engine.Infrastructure.Authorization;

namespace Crawlstone.Security.SignIn;

public static class SignInPolicies
{
    // Signed in and a member of the required group
    public const string Dashboard = "Dashboard";
}
