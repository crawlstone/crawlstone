namespace Crawlstone.Engine.Infrastructure.Security.Authentication;

/// <summary>
/// The key a request came with.
/// </summary>
/// <param name="Id">The id of the API key.</param>
/// <param name="Name">The name of the key.</param>
/// <param name="LastFour">
/// The last four characters of the secret sent, which after a rotation may be the old one.
/// </param>
/// <param name="RequestsPerMinute">The rate limit of the key, <c>null</c> when the setting applies.</param>
/// <param name="ExpiresAt">When the secret sent expires, <c>null</c> for never.</param>
public sealed record PresentedKey(
    Guid Id,
    string Name,
    string LastFour,
    int? RequestsPerMinute,
    DateTimeOffset? ExpiresAt
);
