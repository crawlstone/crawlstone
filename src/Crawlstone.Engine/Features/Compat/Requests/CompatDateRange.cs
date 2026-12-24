namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The days a search is narrowed to, as `2026-01-31`.</summary>
internal sealed record CompatDateRange(string? From, string? To);
