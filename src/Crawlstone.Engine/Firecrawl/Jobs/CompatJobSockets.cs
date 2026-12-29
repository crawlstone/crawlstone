using System.Net.WebSockets;
using System.Text.Json;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Shutdown;

namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// Sends what is new about a running job to the watchers of Firecrawl's SDKs.
/// Whatever ends that, the socket closes cleanly, and the SDKs ask the same address without one for the rest.
/// </summary>
// So no message tells the end: the `done` of the SDKs is always "completed", and has only the documents it brings
internal sealed partial class CompatJobSockets(
    RequestDelegate next, ICompatJobs jobs, ApiKeyStorage keys, TimeProvider time, NetworkClock clock,
    ShutdownSignal shutdown, ILogger<CompatJobSockets> logger)
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan SendLimit = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan CloseLimit = TimeSpan.FromSeconds(3);

    private readonly SocketPlaces _places = new();

    public async Task InvokeAsync(HttpContext context)
    {
        var watched = context.GetEndpoint()?.Metadata.GetMetadata<WatchedJobAttribute>();

        if (watched is null || !context.WebSockets.IsWebSocketRequest)
        {
            await next(context);
            return;
        }

        var watch = new Watch(watched, Guid.Parse($"{context.Request.RouteValues["id"]}"), context);

        // Refused like the same request without a socket
        await LookAsync(watch, skip: 0, context.RequestAborted);

        // A client that asks for a protocol fails without one in the answer. This one is the key, so never log it
        using var socket = await context.WebSockets
            .AcceptWebSocketAsync(context.WebSockets.WebSocketRequestedProtocols.FirstOrDefault());
        await ServeAsync(watch, socket);
    }

    private async Task ServeAsync(Watch watch, WebSocket socket)
    {
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(
            watch.Context.RequestAborted, shutdown.Stopping);
        var leaving = WaitForLeaveAsync(socket, ending);

        await SendAllAsync(watch, socket, ending.Token);
        await CloseAsync(socket, leaving);
    }

    private async Task SendAllAsync(Watch watch, WebSocket socket, CancellationToken cancellationToken)
    {
        var keyId = watch.Context.User.Key!.Id;
        if (!_places.TryEnter(keyId)) return;

        try
        {
            await SendNewsAsync(watch, socket, cancellationToken);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested || socket.State is not WebSocketState.Open)
        {
            // The client has left, or the host stops
        }
        catch (Exception exception)
        {
            LogFailed(exception, watch.JobId);
        }
        finally
        {
            _places.Leave(keyId);
        }
    }

    private async Task SendNewsAsync(Watch watch, WebSocket socket, CancellationToken cancellationToken)
    {
        var sent = 0;
        (int, int)? told = null;

        while (await IsWelcomeAsync(watch.Context.Request, cancellationToken))
        {
            var status = await LookAsync(watch, sent, cancellationToken);
            if (status.CompletedAt is not null) return;

            var counts = (status.Total, status.Completed);
            if (counts != told || status.Data.Count > 0) await SendAsync(socket, status, cancellationToken);

            told = counts;
            sent += status.Data.Count;
            if (status.Data.Count == 0) await Task.Delay(Interval, clock.Provider, cancellationToken);
        }
    }

    // A key that was revoked or replaced meanwhile gets nothing more
    private async Task<bool> IsWelcomeAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (ApiKeySecret.Parse(ApiKeyHeaders.ReadFrom(request)!) is not { } secret) return false;

        var stored = await keys.FindAsync(secret, cancellationToken);
        return stored?.Open(secret, time.GetUtcNow()) is not null;
    }

    private Task<CompatJobStatus> LookAsync(Watch watch, int skip, CancellationToken cancellationToken) =>
        jobs.GetAsync(
            new CompatJobPart(watch.Job.Kind, watch.JobId, skip), watch.Context.Request, watch.Context.User.Caller,
            cancellationToken);

    private async Task SendAsync(
        WebSocket socket, CompatJobStatus status, CancellationToken cancellationToken)
    {
        // Or a client that reads nothing would keep its place
        using var limit = new Deadline(SendLimit, clock, cancellationToken);

        var message = JsonSerializer.SerializeToUtf8Bytes(new CompatJobMessage(status), CrawlstoneJson.Options);
        await socket.SendAsync(message, WebSocketMessageType.Text, endOfMessage: true, limit.Token);
    }

    // Nothing a client sends counts, but only reading it tells that the client closes
    private static async Task WaitForLeaveAsync(WebSocket socket, CancellationTokenSource ending)
    {
        var ignored = new byte[1_024];

        try
        {
            while (socket.State is WebSocketState.Open or WebSocketState.CloseSent)
            {
                await socket.ReceiveAsync(ignored, CancellationToken.None);
            }
        }
        catch (Exception)
        {
            // Gone without a word
        }

        await ending.CancelAsync();
    }

    private async Task CloseAsync(WebSocket socket, Task leaving)
    {
        using var limit = new Deadline(CloseLimit, clock, CancellationToken.None);

        try
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, limit.Token);

            await leaving.WaitAsync(limit.Token);
        }
        catch (Exception)
        {
            // It has left already, or doesn't answer
            socket.Abort();
            await leaving;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The watcher of job {JobId} was closed after a failure")]
    private partial void LogFailed(Exception exception, Guid jobId);

    private sealed record Watch(WatchedJobAttribute Job, Guid JobId, HttpContext Context);
}
