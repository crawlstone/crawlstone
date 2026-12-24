namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>The one time a secret is known. After a rotation the old one stops at `OldExpiresAt`.</summary>
public sealed record IssuedApiKey(Guid Id, string Name, ApiKeySecret Secret, DateTimeOffset? OldExpiresAt = null);
