namespace Crawlstone.Engine.Features.Fetching.Robots;

// A robots.txt as read for one agent, or why it can't be read
internal sealed record KnownRobots(string Agent, string? Failure, RobotsFile File);
