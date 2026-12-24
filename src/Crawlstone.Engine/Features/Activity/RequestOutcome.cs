namespace Crawlstone.Engine.Features.Activity;

/// <summary>How a request ended. The log stores the number, so a new outcome goes at the end.</summary>
public enum RequestOutcome
{
    Succeeded,
    Failed,
    Cancelled
}
