namespace Crawlstone.Engine.ApiKeys.Events;

/// <summary>
/// The key and, during a rotation, its old secret stopped for good.
/// </summary>
public sealed record ApiKeyRevoked;
