using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>How the browser rung loads a page.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BrowserOptions
{
    public BrowserMode Mode { get; init; }

    public int WaitForMs { get; init; }

    public string? WaitForSelector { get; init; }

    public bool Mobile { get; init; }

    public bool BlockAds { get; init; } = true;

    public IReadOnlyList<PageAction> Actions { get; init; } = [];
}
