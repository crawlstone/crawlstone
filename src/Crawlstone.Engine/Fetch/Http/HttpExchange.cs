using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Fetch.Http;

// One request and its answer, whose connection is given back on every path
internal sealed class HttpExchange(
    HttpEgressPool pool, EgressNetwork network, RequestHeaders headers, BodyReader bodies, HostGate gate,
    RetryAfter retryAfter, NetworkClock clock)
{
    private readonly CarriedAnswers _carried = new(network);

    private readonly ProxyLogins _logins = new(network, clock);

    public async Task<HttpAnswer> GetAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        try
        {
            return await GetWithFallbackAsync(visit, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw NetworkFailures.Translate(exception, visit.Url);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // An aborted read can surface as an I/O error
            throw new OperationCanceledException(exception.Message, exception, cancellationToken);
        }
    }

    // Some servers offer HTTP/2 and then break it
    private async Task<HttpAnswer> GetWithFallbackAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        try
        {
            return await SendAsync(visit, HttpVersion.Version20, cancellationToken);
        }
        catch (Exception exception) when (NetworkFailures.IsHttp2Failure(exception))
        {
            return await SendAsync(visit, HttpVersion.Version11, cancellationToken);
        }
    }

    private Task<HttpAnswer> SendAsync(HttpVisit visit, Version version, CancellationToken cancellationToken) =>
        SendAsync(visit, version, _logins.HasAsked(visit), cancellationToken);

    private async Task<HttpAnswer> SendAsync(
        HttpVisit visit, Version version, bool logsIn, CancellationToken cancellationToken)
    {
        // Some proxies read the first request of a connection and hand on all others as they are, password included
        var isAlone = visit.Carrier?.Credentials is not null;

        using var message = CreateMessage(visit, version, logsIn);
        using var egress = isAlone
            ? pool.RentAlone(visit.Egress, visit.SkipTls)
            : pool.Rent(visit.Egress, visit.SkipTls);

        try
        {
            return await SendAsync(egress, message, visit, logsIn, cancellationToken);
        }
        finally
        {
            visit.Traffic.Add(egress.TakeTraffic(visit.Url));
        }
    }

    private async Task<HttpAnswer> SendAsync(
        HttpEgress egress, HttpRequestMessage message, HttpVisit visit, bool logsIn,
        CancellationToken cancellationToken)
    {
        using var response = await AskAsync(egress, message, visit, cancellationToken);

        var answer = HttpAnswer.Of(visit.Url, response, []);
        var isAskedFor = answer.StatusCode is 407
            && visit.Carrier is { } proxy
            && await _logins.IsAskedForAsync(visit, proxy, logsIn, cancellationToken);

        if (isAskedFor)
        {
            response.Dispose();
            return await SendAsync(visit, message.Version, logsIn: true, cancellationToken);
        }

        await _carried.EnsureOfSiteAsync(visit, answer, cancellationToken);
        CloseGateWhenAsked(answer);
        if (answer.Location is not null) return answer;
        if (visit is { Purpose: FetchPurpose.Page, TakesFiles: false }) MediaTypes.EnsureReadable(answer.ContentType);

        var body = await ReadBodyAsync(response, visit.Limit, cancellationToken);

        return answer with
        {
            Body = body
        };
    }

    private async Task<HttpResponseMessage> AskAsync(
        HttpEgress egress, HttpRequestMessage message, HttpVisit visit, CancellationToken cancellationToken)
    {
        try
        {
            return await egress.SendAsync(message, cancellationToken);
        }
        catch (Exception exception) when (NetworkFailures.IsBrokenOff(exception))
        {
            await _carried.EnsureBrokenBySiteAsync(visit, cancellationToken);
            throw;
        }
    }

    private HttpRequestMessage CreateMessage(HttpVisit visit, Version version, bool logsIn)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, visit.Url)
        {
            Version = version,
            VersionPolicy = HttpVersionPolicy.RequestVersionOrLower
        };

        headers.Apply(message, visit);
        if (logsIn) message.Headers.ProxyAuthorization = HttpTunnel.LoginOf(visit.Carrier!.Credentials!);

        return message;
    }

    private void CloseGateWhenAsked(HttpAnswer answer)
    {
        if (answer.StatusCode is not (429 or 503)) return;

        if (retryAfter.Read(answer.Headers) is { } wait) gate.Close(answer.Url.IdnHost, wait);
    }

    private async Task<byte[]> ReadBodyAsync(
        HttpResponseMessage response, BodyLimit limit, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength > limit.Bytes && !limit.CutsOff) throw BodyReader.TooLarge(limit);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var unpacked = Unpacked(stream, response.Content.Headers);

        return await bodies.ReadAsync(unpacked, limit, cancellationToken);
    }

    // The handler knows `gzip` alone, while old servers call the same `x-gzip`
    private static Stream Unpacked(Stream stream, HttpContentHeaders headers) =>
        "x-gzip".Equals(headers.ContentEncoding.LastOrDefault(), StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(stream, CompressionMode.Decompress)
            : stream;
}
