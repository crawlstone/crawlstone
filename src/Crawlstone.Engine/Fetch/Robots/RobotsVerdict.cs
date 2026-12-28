using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Fetch.Robots;

internal sealed record RobotsVerdict(string? Denial, TimeSpan CrawlDelay)
{
    public static RobotsVerdict Allowed { get; } = new(null, TimeSpan.Zero);

    public bool IsAllowed => Denial is null;

    public void ThrowIfDenied()
    {
        if (Denial is not null) throw new CrawlstoneException(new CrawlstoneError(ErrorCode.RobotsDenied, Denial));
    }
}
