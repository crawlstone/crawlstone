namespace Crawlstone.Engine.Features.Jobs;

/// <summary>A part of a list; `Next` asks for the part after it and is null at the end.</summary>
public sealed record ItemPage<T>(IReadOnlyList<T> Items, string? Next);
