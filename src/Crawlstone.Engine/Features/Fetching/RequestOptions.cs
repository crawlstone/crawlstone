using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>How a page is requested.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RequestOptions
{
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    public int TimeoutMs { get; init; } = 60_000;

    public bool SkipTlsVerification { get; init; }

    public ProxyUse Proxy { get; init; }

    public string? Country { get; init; }

    public IReadOnlyList<string> Languages { get; init; } = [];
}
