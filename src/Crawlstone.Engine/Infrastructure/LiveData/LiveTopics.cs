namespace Crawlstone.Engine.Infrastructure.LiveData;

public static class LiveTopics
{
    public const string Requests = "requests";

    public const string Jobs = "jobs";

    public const string Settings = "settings";

    public static string Job(Guid jobId) => $"job:{jobId}";
}
