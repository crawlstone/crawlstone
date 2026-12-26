using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Http;

// Credentials are part of the egress, because an open tunnel is reused whatever the password
internal sealed record HttpEgressKey(Egress Egress, bool SkipTls, bool IsSingleUse, TimeSpan ConnectTimeout);
