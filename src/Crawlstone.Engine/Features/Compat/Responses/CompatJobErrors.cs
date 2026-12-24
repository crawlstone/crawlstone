namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>The pages of a job that could not be fetched, those that robots.txt closes apart.</summary>
public sealed record CompatJobErrors(IReadOnlyList<CompatPageError> Errors, IReadOnlyList<string> RobotsBlocked)
{
    public bool Success => true;
}
