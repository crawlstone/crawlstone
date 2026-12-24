namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>What a member fills in for a new key; `ApiKeyIssued` says what the empty fields mean.</summary>
public sealed record IssueApiKey(string Name, int? RequestsPerMinute = null, DateTimeOffset? ExpiresAt = null);
