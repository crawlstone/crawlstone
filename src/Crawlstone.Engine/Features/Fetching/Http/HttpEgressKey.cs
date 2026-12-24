namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>
/// What a handler's connections have in common. The credentials are part of the egress, because an open tunnel is
/// used again whatever the password.
/// </summary>
internal sealed record HttpEgressKey(Egress Egress, bool SkipTls, bool IsSingleUse, TimeSpan ConnectTimeout);
