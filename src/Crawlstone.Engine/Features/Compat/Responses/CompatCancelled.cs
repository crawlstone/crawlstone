namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatCancelled
{
    public bool Success => true;

    public string Status => "cancelled";
}
