namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>How much a key was used. Beside the key, since it changes all the time and has no history.</summary>
public sealed record ApiKeyUsage(Guid Id, DateTimeOffset LastUsedAt, long Requests)
{
    // Two instances count apart from each other, so either can hold the later time
    public ApiKeyUsage Plus(ApiKeyUsage other) =>
        this with
        {
            LastUsedAt = LastUsedAt > other.LastUsedAt ? LastUsedAt : other.LastUsedAt,
            Requests = Requests + other.Requests
        };
}
