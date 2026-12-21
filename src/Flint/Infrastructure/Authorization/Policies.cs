namespace Flint.Infrastructure.Authorization;

public static class Policies
{
    // Signed in and a member of the required Authentik group
    public const string Dashboard = "Dashboard";
}
