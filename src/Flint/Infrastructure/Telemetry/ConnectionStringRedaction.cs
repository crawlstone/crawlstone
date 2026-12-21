using System.Diagnostics;
using OpenTelemetry;

namespace Flint.Infrastructure.Telemetry;

// Npgsql tags each command's span with the connection string, user name included, which no exporter needs
public sealed class ConnectionStringRedaction : BaseProcessor<Activity>
{
    public const string ConnectionStringTag = "db.connection_string";

    // Runs before the exporters' processors; setting a tag to null removes it
    public override void OnEnd(Activity data) => data.SetTag(ConnectionStringTag, null);
}
