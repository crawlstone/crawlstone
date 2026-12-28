using System.Diagnostics;
using System.Reflection;
using OpenTelemetry;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

// Nothing is lost: the request log knows it, under the request id
/// <summary>
/// Takes out of every span what tells which site, address or account it was about.
/// </summary>
public sealed class SpanRedaction : BaseProcessor<System.Diagnostics.Activity>
{
    private const string ExceptionEvent = "exception";

    private const string TypeTag = "exception.type";

    // .NET has no other way to take an event back
    private static readonly FieldInfo? Events =
        typeof(System.Diagnostics.Activity).GetField("_events", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly string[] Private =
    [
        "url.full",
        "url.path",
        "url.query",
        "server.address",
        "client.address",
        "network.peer.address",
        "user_agent.original",
        "http.url",
        "db.user",
        "db.connection_string",
        "net.peer.ip",
        "net.peer.name"
    ];

    // Runs before the exporters' processors; setting a tag to null removes it
    public override void OnEnd(System.Diagnostics.Activity data)
    {
        foreach (var name in Private)
        {
            data.SetTag(name, null);
        }

        // Free text, which names a host as often as not
        if (data.StatusDescription is not null) data.SetStatus(data.Status);
        HideExceptions(data);
    }

    // Their messages quote hosts and the values Postgres refuses. An event can't be changed, only replaced
    private static void HideExceptions(System.Diagnostics.Activity data)
    {
        var types = data.Events
            .Where(happened => happened.Name == ExceptionEvent)
            .Select(happened => happened.Tags.FirstOrDefault(tag => tag.Key == TypeTag))
            .ToList();

        if (types.Count == 0) return;

        Clear(data);

        foreach (var type in types)
        {
            data.AddEvent(new ActivityEvent(ExceptionEvent, data.StartTimeUtc + data.Duration, [type]));
        }
    }

    private static void Clear(System.Diagnostics.Activity data)
    {
        // Without the field no exporter gets the span
        if (Events is null) data.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
        else Events.SetValue(data, null);
    }
}
