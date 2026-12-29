using System.Net;
using System.Text;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Fetch.Gateway;

// One connection of Chrome: it proves its session, then becomes a tunnel or carries one request
internal sealed class GatewayConnection(EgressGateway gateway, Stream client)
{
    // Marks an answer of the gateway itself, which a site never can: it is removed from theirs
    public const string Mark = "Crawlstone-Gateway";

    private const int BufferSize = 64 * 1024;

    private static readonly TimeSpan IdleLimit = TimeSpan.FromSeconds(60);

    // For whoever has not said yet which session is theirs
    private static readonly TimeSpan HeadLimit = TimeSpan.FromSeconds(10);

    // Between Chrome and the gateway each connection carries one request
    private static readonly HashSet<string> Replaced =
        new(["Connection", "Keep-Alive", "Proxy-Connection", Mark], StringComparer.OrdinalIgnoreCase);

    private readonly HeadReader _fromClient = new(client);

    public async Task ServeAsync(CancellationToken cancellationToken)
    {
        if (await ReadRequestAsync(cancellationToken) is not var (request, session)) return;

        using var place = session.TryEnter();
        using var watch = new IdleWatch(IdleLimit, gateway.Clock, session.Ended);
        await using var stop = cancellationToken.Register(watch.Stop);

        if (place is null)
            await AnswerAsync(HttpStatusCode.ServiceUnavailable, watch.Token);
        else
            await ConnectAsync(request, session, watch);
    }

    // Chrome sends the password only after it was asked, mostly on the same connection
    private async Task<(GatewayRequest Request, GatewaySession Session)?> ReadRequestAsync(
        CancellationToken cancellationToken)
    {
        using var limit = new IdleWatch(HeadLimit, gateway.Clock, cancellationToken);

        while (await _fromClient.ReadAsync(limit.Token) is { } head)
        {
            if (GatewayRequest.Parse(head) is not { } request)
            {
                await AnswerAsync(HttpStatusCode.BadRequest, limit.Token);
                return null;
            }

            if (gateway.SessionOf(request.Authorization) is { } session) return (request, session);

            // The body of a refused request would be read as the next one
            await ChallengeAsync(isLast: request.BodyLength != 0, limit.Token);
            if (request.BodyLength == 0) continue;

            // The end of a chunked one is not looked for: the client ends once it has the answer
            await SkipBodyAsync(request.BodyLength ?? long.MaxValue, limit.Token);
            return null;
        }

        return null;
    }

    // Closed with a part of it unread the connection is reset, and the client may lose the answer with it
    private async Task SkipBodyAsync(long length, CancellationToken cancellationToken)
    {
        var left = length - _fromClient.Rest.Length;
        var buffer = new byte[BufferSize];

        while (left > 0 && await client.ReadAsync(buffer, cancellationToken) is > 0 and var count)
        {
            left -= count;
        }
    }

    private async Task ConnectAsync(GatewayRequest request, GatewaySession session, IdleWatch watch)
    {
        try
        {
            await using var site = await gateway.DialAsync(request.Target, session, watch.Token);
            session.Record(request.Target, null);
            watch.Touch();

            if (request.IsTunnel)
                await TunnelAsync(request, site, session, watch);
            else
                await ForwardAsync(request, site, session, watch);
        }
        catch (CrawlstoneException failure)
        {
            session.Record(request.Target, failure);
            FetchTelemetry.RecordRefusal(failure.Error.Code);
            await AnswerAsync(StatusOf(failure), watch.Token);
        }
    }

    private static HttpStatusCode StatusOf(CrawlstoneException failure) =>
        failure.Error.Code is ErrorCode.BlockedAddress
            ? HttpStatusCode.Forbidden
            : HttpStatusCode.BadGateway;

    private async Task TunnelAsync(GatewayRequest request, Stream site, GatewaySession session, IdleWatch watch)
    {
        using var tunnel = session.Add(request.Target, watch.Stop);
        await client.WriteAsync("HTTP/1.1 200 Connected\r\n\r\n"u8.ToArray(), watch.Token);
        await site.WriteAsync(_fromClient.Rest, watch.Token);

        await UntilOneEndsAsync(
            CopyAsync(client, site, session, watch),
            CopyAsync(site, client, session, watch),
            watch);
    }

    private async Task ForwardAsync(GatewayRequest request, Stream site, GatewaySession session, IdleWatch watch)
    {
        if (request.BodyLength is not { } length)
        {
            await AnswerAsync(HttpStatusCode.LengthRequired, watch.Token);
            return;
        }

        await site.WriteAsync(Encoding.Latin1.GetBytes(request.ToSiteHead()), watch.Token);

        await UntilOneEndsAsync(
            SendBodyAsync(length, site, session, watch),
            ReturnAnswerAsync(request, site, session, watch),
            watch);
    }

    // Exactly the body: whatever Chrome sent behind it would reach this site, whoever it was meant for
    private async Task SendBodyAsync(long length, Stream site, GatewaySession session, IdleWatch watch)
    {
        var first = _fromClient.Rest;
        first = first[..(int)Math.Min(first.Length, length)];
        var isTaken = await IsTakenAsync(site, first, watch);

        var left = length - first.Length;
        var buffer = new byte[BufferSize];

        while (left > 0)
        {
            var room = (int)Math.Min(left, buffer.Length);
            var count = await client.ReadAsync(buffer.AsMemory(0, room), watch.Token);
            if (count == 0) return;

            left -= count;
            watch.Touch();
            session.Count(count);
            isTaken = isTaken && await IsTakenAsync(site, buffer.AsMemory(0, count), watch);
        }

        // Returns once Chrome has what it wanted and hangs up
        await client.ReadAtLeastAsync(buffer, 1, throwOnEndOfStream: false, watch.Token);
    }

    // A site may have answered before it stopped to listen, so its answer decides and not this
    private static async Task<bool> IsTakenAsync(Stream site, ReadOnlyMemory<byte> part, IdleWatch watch)
    {
        try
        {
            await site.WriteAsync(part, watch.Token);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private async Task ReturnAnswerAsync(
        GatewayRequest request, Stream site, GatewaySession session, IdleWatch watch)
    {
        var fromSite = new HeadReader(site)
        {
            TakesBareLines = true
        };

        while (true)
        {
            var head = await ReadHeadAsync(request, fromSite, watch);
            var lines = head?.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n') ?? [];
            if (lines.Length == 0 || HeaderLines.Parse(lines.Skip(1)) is not { } headers)
            {
                await AnswerAsync(HttpStatusCode.BadGateway, watch.Token);
                return;
            }

            await client.WriteAsync(Encoding.Latin1.GetBytes(WithoutReuse(lines[0], headers)), watch.Token);
            if (!IsInterim(lines[0])) break;
        }

        await client.WriteAsync(fromSite.Rest, watch.Token);
        await CopyAsync(site, client, session, watch);
    }

    // Without an answer Chrome may send the request again by itself, which a form must not be
    private static async Task<string?> ReadHeadAsync(GatewayRequest request, HeadReader fromSite, IdleWatch watch)
    {
        try
        {
            var head = await fromSite.ReadAsync(watch.Token);

            // Whether a site that breaks off resets or closes is a matter of who is faster, so both end the same
            return fromSite.HasEnded
                ? throw new EndOfStreamException()
                : head;
        }
        catch (IOException) when (!request.IsRepeatable)
        {
            return null;
        }
    }

    private static string WithoutReuse(string status, IReadOnlyList<KeyValuePair<string, string>> headers)
    {
        var kept = headers.Where(header => !Replaced.Contains(header.Key));

        return HeaderLines.Write(status, [.. kept, new("Connection", "close")]);
    }

    // `HTTP/1.1 103 Early Hints` and its kind come before the answer itself
    private static bool IsInterim(string status) => status.Split(' ') is [_, ['1', _, _], ..];

    private static async Task CopyAsync(Stream from, Stream to, GatewaySession session, IdleWatch watch)
    {
        var buffer = new byte[BufferSize];

        while (await from.ReadAsync(buffer, watch.Token) is > 0 and var count)
        {
            watch.Touch();
            session.Count(count);
            await to.WriteAsync(buffer.AsMemory(0, count), watch.Token);
        }
    }

    // Neither side has anything to say to a peer that is gone
    private static async Task UntilOneEndsAsync(Task first, Task second, IdleWatch watch)
    {
        await Task.WhenAny(first, second);
        watch.Stop();
        await Task.WhenAll(first, second);
    }

    private Task ChallengeAsync(bool isLast, CancellationToken cancellationToken) =>
        WriteAsync(
            HttpStatusCode.ProxyAuthenticationRequired,
            [
                new("Proxy-Authenticate", "Basic realm=\"crawlstone\""),
                new("Connection", isLast ? "close" : "keep-alive")
            ],
            cancellationToken);

    private Task AnswerAsync(HttpStatusCode status, CancellationToken cancellationToken) =>
        WriteAsync(status, [new("Connection", "close")], cancellationToken);

    private async Task WriteAsync(
        HttpStatusCode status, KeyValuePair<string, string>[] headers, CancellationToken cancellationToken)
    {
        var head = HeaderLines.Write(
            $"HTTP/1.1 {(int)status} {status}",
            [new(Mark, "1"), new("Content-Length", "0"), .. headers]);

        await client.WriteAsync(Encoding.ASCII.GetBytes(head), cancellationToken);
    }
}
