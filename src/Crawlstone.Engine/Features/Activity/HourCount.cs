namespace Crawlstone.Engine.Features.Activity;

/// <summary>The requests that began in one hour, by how they ended.</summary>
public sealed record HourCount(DateTimeOffset Start, int Succeeded, int Failed, int Cancelled)
{
    public int Total => Succeeded + Failed + Cancelled;
}
