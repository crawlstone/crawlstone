namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// How a request ended.
/// </summary>
public enum RequestOutcome
{
    // The log stores the number, so a new outcome goes at the end
    Succeeded,
    Failed,
    Cancelled
}
