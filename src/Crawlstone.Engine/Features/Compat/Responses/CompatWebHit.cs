namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatWebHit : CompatPageHit
{
    public string? Description { get; init; }
}
