namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>A hit as the provider told it, its texts without markup: nothing in it is checked yet.</summary>
internal sealed record ProviderHit(
    string? Url,
    string? Title,
    string? Description = null,
    string? Date = null,
    string? ImageUrl = null,
    int? ImageWidth = null,
    int? ImageHeight = null);
