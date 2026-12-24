using System.Text.Json;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>A webhook that is more than an address. What is null was not sent.</summary>
internal sealed record CompatWebhook
{
    public string? Url { get; init; }

    public IReadOnlyDictionary<string, string>? Headers { get; init; }

    // Any values
    public IReadOnlyDictionary<string, JsonElement>? Metadata { get; init; }

    public IReadOnlyList<string>? Events { get; init; }
}
