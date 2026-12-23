namespace Crawlstone.Infrastructure.Authorization;

public static class Policies
{
    // A valid API key, whatever else the request carries
    public const string Api = "Api";

    // Signed in and a member of the required Authentik group
    public const string Dashboard = "Dashboard";
}
