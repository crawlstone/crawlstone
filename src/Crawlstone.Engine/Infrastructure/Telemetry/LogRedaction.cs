using OpenTelemetry;
using OpenTelemetry.Logs;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

// Nothing is lost: the console has the whole exception
/// <summary>
/// Takes the messages of exceptions out of the exported logs, since they quote hosts, addresses and accounts.
/// Their types and stack traces stay.
/// </summary>
public sealed class LogRedaction : BaseProcessor<LogRecord>
{
    // Runs before the exporters' processors, which would add the messages themselves
    public override void OnEnd(LogRecord data)
    {
        if (data.Exception is not { } exception) return;

        data.Attributes =
        [
            .. data.Attributes ?? [],
            new("exception.type", exception.GetType().FullName),
            new("exception.stacktrace", Trace(exception))
        ];

        data.Exception = null;
    }

    // From the outside in, as .NET writes them, but without a message
    private static string Trace(Exception exception)
    {
        var lines = new List<string?>();

        for (var current = exception; current is not null; current = current.InnerException)
        {
            lines.Add(current.GetType().FullName);
            if (current.StackTrace is { } frames) lines.Add(frames);
        }

        return string.Join('\n', lines);
    }
}
