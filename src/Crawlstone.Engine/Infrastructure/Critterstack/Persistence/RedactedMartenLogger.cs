using Marten;
using Marten.Services;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Persistence;

/// <summary>
/// Logs a command's SQL and failure, never its parameter values, which may be a person's data.
/// </summary>
public sealed partial class RedactedMartenLogger(ILogger<IDocumentStore> logger) : IMartenLogger, IMartenSessionLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => this;

    public void SchemaChange(string sql) => LogSchemaChange(logger, sql);

    public void LogSuccess(NpgsqlCommand command) => LogExecuted(logger, command.CommandText);

    public void LogSuccess(NpgsqlBatch batch) => LogExecuted(logger, SqlOf(batch));

    public void LogFailure(NpgsqlCommand command, Exception ex) => LogFailed(logger, ex, command.CommandText);

    public void LogFailure(NpgsqlBatch batch, Exception ex) => LogFailed(logger, ex, SqlOf(batch));

    public void LogFailure(Exception ex, string message) => LogFailedWith(logger, ex, message);

    // Marten's change set holds the documents themselves, so nothing of it is logged
    public void RecordSavedChanges(IDocumentSession session, IChangeSet commit)
    {
    }

    public void OnBeforeExecute(NpgsqlCommand command)
    {
    }

    public void OnBeforeExecute(NpgsqlBatch batch)
    {
    }

    private static string SqlOf(NpgsqlBatch batch) =>
        string.Join(
            Environment.NewLine,
            batch.BatchCommands.Select((NpgsqlBatchCommand command) => command.CommandText)
        );

    [LoggerMessage(Level = LogLevel.Information, Message = "Marten changed the schema: {Sql}")]
    private static partial void LogSchemaChange(ILogger logger, string sql);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Marten executed {Sql}")]
    private static partial void LogExecuted(ILogger logger, string sql);

    [LoggerMessage(Level = LogLevel.Error, Message = "Marten failed executing {Sql}")]
    private static partial void LogFailed(ILogger logger, Exception exception, string sql);

    [LoggerMessage(Level = LogLevel.Error, Message = "Marten failed: {Failure}")]
    private static partial void LogFailedWith(ILogger logger, Exception exception, string failure);
}
