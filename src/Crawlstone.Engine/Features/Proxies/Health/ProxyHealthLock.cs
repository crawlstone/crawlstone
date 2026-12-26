using Marten;
using Npgsql;

namespace Crawlstone.Engine.Features.Proxies.Health;

internal static class ProxyHealthLock
{
    private const string LockHealth = "select pg_advisory_xact_lock(hashtextextended('crawlstone_proxy_health', 0))";

    extension(IDocumentSession session)
    {
        // Held until the transaction ends: two instances that add to one count would lose one of the two
        public async Task LockHealthAsync(CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(LockHealth, session.Connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
