using Crawlstone.Engine.ApiKeys.Secrets;

namespace Crawlstone.Engine.ApiKeys.Requests;

/// <summary>
/// A new secret, the one time it is known.
/// </summary>
/// <param name="Id">The id of the key.</param>
/// <param name="Name">The name of the key.</param>
/// <param name="Secret">The new secret.</param>
/// <param name="OldExpiresAt">When the secret a rotation replaced stops, <c>null</c> when none still works.</param>
public sealed record IssuedApiKey(Guid Id, string Name, ApiKeySecret Secret, DateTimeOffset? OldExpiresAt = null);
