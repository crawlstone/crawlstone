namespace Crawlstone.Engine.Features.Compat.Requests;

// The days a search is narrowed to, as `2026-01-31`
internal sealed record CompatDateRange(string? From, string? To);
