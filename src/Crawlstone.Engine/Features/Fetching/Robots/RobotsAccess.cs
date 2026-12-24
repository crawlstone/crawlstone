namespace Crawlstone.Engine.Features.Fetching.Robots;

/// <summary>How a robots.txt is fetched: the way its page is.</summary>
internal sealed record RobotsAccess(Egress Egress, bool SkipTls);
