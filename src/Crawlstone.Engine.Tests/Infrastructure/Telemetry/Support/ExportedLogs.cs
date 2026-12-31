using System.Collections.Concurrent;
using OpenTelemetry;
using OpenTelemetry.Logs;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;

// As text at once, since OpenTelemetry takes a record back after the export
public sealed class ExportedLogs : BaseProcessor<LogRecord>
{
    private readonly ConcurrentQueue<(string? Category, string Text)> _logs = new();

    public string Of(string category) =>
        string.Join('\n', _logs.Where(log => log.Category == category).Select(log => log.Text));

    public override void OnEnd(LogRecord data)
    {
        var attributes = data.Attributes?.Select(attribute => $"{attribute.Key}={attribute.Value}") ?? [];
        var text = $"{data.FormattedMessage} {string.Join(' ', attributes)} {data.Exception}";

        _logs.Enqueue((data.CategoryName, text));
    }
}
