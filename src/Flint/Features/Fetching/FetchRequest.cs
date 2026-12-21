namespace Flint.Features.Fetching;

public sealed record FetchRequest(
    Uri Url,
    FetchNeeds Needs,
    IReadOnlyDictionary<string, string> Headers,
    bool SkipTls,
    ProxyUse Proxy,
    string? Country,
    IReadOnlyList<string> Languages,
    TimeSpan Timeout,
    FetchPurpose Purpose);
