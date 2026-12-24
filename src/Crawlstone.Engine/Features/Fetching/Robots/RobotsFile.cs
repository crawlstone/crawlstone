namespace Crawlstone.Engine.Features.Fetching.Robots;

/// <summary>What a robots.txt asks of one agent, after RFC 9309.</summary>
internal sealed record RobotsFile(
    IReadOnlyList<RobotsRule> Rules,
    IReadOnlyList<string> Sitemaps,
    TimeSpan CrawlDelay)
{
    private const string OwnPath = "/robots.txt";

    public static RobotsFile Empty { get; } = new([], [], TimeSpan.Zero);

    public static RobotsFile Parse(string content, string agent) => new RobotsParser(agent).Parse(content);

    /// <summary>The longest matching rule wins, and allow wins a tie.</summary>
    public bool Allows(Uri url)
    {
        if (url.AbsolutePath == OwnPath) return true;

        var path = RobotsPaths.OfUrl(url);

        return Rules
            .Where(rule => rule.Matches(path))
            .OrderByDescending(rule => rule.Pattern.Length)
            .ThenByDescending(rule => rule.Allows)
            .Select(rule => rule.Allows)
            .FirstOrDefault(true);
    }
}
