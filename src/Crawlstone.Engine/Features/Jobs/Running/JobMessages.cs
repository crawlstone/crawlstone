using Npgsql;
using Wolverine.RDBMS;
using Wolverine.Util;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>Whether a message about a page of a job still waits or is worked on, on whichever instance.</summary>
internal static class JobMessages
{
    // The body holds the message as JSON, and with it the job's id as text; what is done stays there for a while
    private const string AnyOpen =
        $"""
        select exists (
            select 1
            from {DatabaseConstants.IncomingTable}
            where status <> 'Handled'
                and message_type = any($2)
                and position(convert_to($1, 'UTF8') in body) > 0)
        """;

    // Any other names the job too, but leaves its pages where they are
    private static readonly string[] OfPages =
    [
        typeof(ScrapeJobPage).ToMessageTypeName(),
        typeof(AbandonJobPage).ToMessageTypeName()
    ];

    public static async Task<bool> AreOpenAsync(
        NpgsqlConnection connection, Guid jobId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(AnyOpen, connection);
        command.Parameters.Add(new() { Value = jobId.ToString() });
        command.Parameters.Add(new() { Value = OfPages });

        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }
}
