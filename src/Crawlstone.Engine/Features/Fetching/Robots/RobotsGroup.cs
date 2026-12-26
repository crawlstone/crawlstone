namespace Crawlstone.Engine.Features.Fetching.Robots;

// Everything the file's groups for one agent say, merged
internal sealed class RobotsGroup
{
    public List<RobotsRule> Rules { get; } = [];

    public TimeSpan CrawlDelay { get; set; }

    // Whether the file names the agent at all, with rules or without
    public bool IsNamed { get; set; }
}
