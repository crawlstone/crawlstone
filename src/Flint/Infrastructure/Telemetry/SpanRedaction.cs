using System.Diagnostics;
using OpenTelemetry;

namespace Flint.Infrastructure.Telemetry;

/// <summary>
/// Takes out of every span what tells which site, address or account it was about, whichever library wrote it. The
/// request log knows, under the request's id.
/// </summary>
public sealed class SpanRedaction : BaseProcessor<Activity>
{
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

    private readonly ActivityListener _exceptions = new()
    {
        ShouldListenTo = source => source.Name == "System.Net.Http",
        ExceptionRecorder = HideText
    };

    public SpanRedaction() => ActivitySource.AddActivityListener(_exceptions);

    // What a listener has set is not set again; the type of the exception stays
    private static void HideText(Activity activity, Exception exception, ref TagList tags)
    {
        tags.Add("exception.message", "");
        tags.Add("exception.stacktrace", "");
    }

    // Runs before the exporters' processors; setting a tag to null removes it
    public override void OnEnd(Activity data)
    {
        foreach (var name in Private)
        {
            data.SetTag(name, null);
        }

        // Free text, which names a host as often as not
        if (data.StatusDescription is not null) data.SetStatus(data.Status);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _exceptions.Dispose();
        base.Dispose(disposing);
    }
}
