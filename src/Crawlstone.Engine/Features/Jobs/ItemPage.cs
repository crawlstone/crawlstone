namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// A part of a list.
/// </summary>
/// <param name="Items">The entries of this part.</param>
/// <param name="Next">The cursor that asks for the part after this one, <c>null</c> at the end.</param>
public sealed record ItemPage<T>(IReadOnlyList<T> Items, string? Next);
