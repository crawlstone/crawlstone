namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// How much a key was used.
/// </summary>
/// <param name="Id">The id of the key.</param>
/// <param name="LastUsedAt">When the key was last used.</param>
/// <param name="Requests">How often the key was used.</param>
public sealed record ApiKeyUsage(Guid Id, DateTimeOffset LastUsedAt, long Requests)
{
    // Stored beside the key, since it changes all the time and has no history

    // Two instances count apart from each other, so either can hold the later time
    public ApiKeyUsage Plus(ApiKeyUsage other) =>
        this with
        {
            LastUsedAt = LastUsedAt > other.LastUsedAt ? LastUsedAt : other.LastUsedAt,
            Requests = Requests + other.Requests
        };
}
