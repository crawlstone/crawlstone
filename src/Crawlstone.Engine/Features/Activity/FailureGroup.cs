namespace Crawlstone.Engine.Features.Activity;

/// <summary>Failed requests of one reason on one host.</summary>
public sealed record FailureGroup(string? ErrorCode, string? Host, int Count);
