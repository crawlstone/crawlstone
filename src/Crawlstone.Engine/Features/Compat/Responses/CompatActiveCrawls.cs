namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatActiveCrawls(IReadOnlyList<CompatActiveCrawl> Crawls)
{
    public bool Success => true;
}
