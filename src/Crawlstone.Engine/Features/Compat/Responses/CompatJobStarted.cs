namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>A job that was started; `Url` tells how it is doing.</summary>
public sealed record CompatJobStarted(
    Guid Id,
    string Url,
    // Of a batch that was told to ignore them
    IReadOnlyList<string>? InvalidURLs,
    string? Warning
)
{
    public bool Success => true;
}
