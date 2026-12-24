namespace Crawlstone.Engine.Features.Fetching;

public sealed record FetchRequest(
    Uri Url,
    FetchNeeds Needs,
    IReadOnlyDictionary<string, string> Headers,
    bool SkipTls,
    ProxyUse Proxy,
    string? Country,
    IReadOnlyList<string> Languages,
    TimeSpan Timeout,
    FetchPurpose Purpose)
{
    /// <summary>Shared by every copy of the request, and by whoever asks for the page.</summary>
    public ActionProgress Progress { get; init; } = new();
}
