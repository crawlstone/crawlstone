using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Robots;

// How a robots.txt is fetched: the way its page is
internal sealed record RobotsAccess(Egress Egress, bool SkipTls);
