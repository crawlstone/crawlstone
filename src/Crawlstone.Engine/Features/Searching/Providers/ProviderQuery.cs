namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>What one call asks a provider for; `Page` counts from 1.</summary>
internal sealed record ProviderQuery(
    string Text,
    SearchSource Source,
    int Count,
    int Page,
    TimeRange? TimeRange,
    string? Country,
    string? Language,
    string? Location,
    bool SafeSearch);
