using System.Text;
using OpenTelemetry;
using OpenTelemetry.Logs;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

// Nothing is lost: the console has the whole exception
/// <summary>
/// Masks what is private in the messages of exceptions before the logs are exported, see <see cref="ErrorText"/>.
/// Their types and stack traces stay.
/// </summary>
public sealed class LogRedaction : BaseProcessor<LogRecord>
{
    // An aggregate can hold thousands, and the first ones tell what happened
    private const int MostInner = 10;

    // Runs before the exporters' processors, which would add the messages as they are
    public override void OnEnd(LogRecord data)
    {
        if (data.Exception is not { } exception) return;

        var attributes = new List<KeyValuePair<string, object?>>(data.Attributes ?? [])
        {
            new("exception.type", exception.GetType().FullName),
            new("exception.stacktrace", Trace(exception))
        };

        if (ErrorText.Of(exception) is { } message) attributes.Add(new("exception.message", message));

        data.Attributes = attributes;
        data.Exception = null;
    }

    private static string Trace(Exception exception)
    {
        var trace = new StringBuilder();
        Write(exception, trace);

        return trace.ToString().TrimEnd('\n');
    }

    // From the outside in, as .NET writes them
    private static void Write(Exception exception, StringBuilder trace)
    {
        var message = ErrorText.Of(exception);
        trace.Append(exception.GetType().FullName);
        trace.Append(message is null ? "\n" : $": {message}\n");
        if (exception.StackTrace is { } frames) trace.Append(frames).Append('\n');

        foreach (var inner in ErrorText.InnerOf(exception).Take(MostInner))
        {
            Write(inner, trace);
        }
    }
}
