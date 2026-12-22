using Npgsql;
using Wolverine.RDBMS;

namespace Flint.Features.Jobs.Running;

/// <summary>Whether a message of a job still waits or is worked on, on whichever instance.</summary>
internal static class JobMessages
{
    // The body holds the message as JSON, and with it the job's id as text; what is done stays there for a while
    private const string AnyOpen =
        $"""
        select exists (
            select 1
            from {DatabaseConstants.IncomingTable}
            where status <> 'Handled' and position(convert_to($1, 'UTF8') in body) > 0)
        """;

    public static async Task<bool> AreOpenAsync(
        NpgsqlConnection connection, Guid jobId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(AnyOpen, connection);
        command.Parameters.Add(new() { Value = jobId.ToString() });

        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }
}
