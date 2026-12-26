namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// The failed requests that share an error code and a host.
/// </summary>
/// <param name="ErrorCode">The code of the error catalog, <c>null</c> when the request left none.</param>
/// <param name="Host">The host asked for, <c>null</c> for a search and for a request that could not be read.</param>
/// <param name="Count">How many requests failed this way.</param>
public sealed record FailureGroup(string? ErrorCode, string? Host, int Count);
