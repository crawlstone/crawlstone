using System.Net;
using Flint.Features.Fetching.Politeness;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>One request and its answer, whose connection is given back on every path.</summary>
internal sealed class HttpExchange(
    HttpEgressPool pool, EgressNetwork network, RequestHeaders headers, BodyReader bodies, HostGate gate,
    RetryAfter retryAfter)
{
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

    private async Task<HttpAnswer> SendAsync(HttpVisit visit, Version version, CancellationToken cancellationToken)
    {
        using var message = CreateMessage(visit, version);
        using var egress = pool.Rent(visit.Egress, visit.SkipTls);
        using var response = await egress.SendAsync(message, cancellationToken);

        var answer = HttpAnswer.Of(visit.Url, response, []);
        await EnsureOfSiteAsync(visit, answer, cancellationToken);
        CloseGateWhenAsked(answer);
        if (answer.Location is not null) return answer;
        if (visit.Purpose is FetchPurpose.Page) MediaTypes.EnsureReadable(answer.ContentType);

        var body = await ReadBodyAsync(response, visit.Limit, cancellationToken);

        return answer with
        {
            Body = body
        };
    }

    private HttpRequestMessage CreateMessage(HttpVisit visit, Version version)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, visit.Url)
        {
            Version = version,
            VersionPolicy = HttpVersionPolicy.RequestVersionOrLower
        };

        headers.Apply(message, visit);

        return message;
    }

    // Without a tunnel the proxy's own refusal arrives as if the site had answered
    private async Task EnsureOfSiteAsync(HttpVisit visit, HttpAnswer answer, CancellationToken cancellationToken)
    {
        if (visit.Egress.Proxy?.Carries(visit.Url) is not true) return;
        if (answer.StatusCode is 407) throw HttpTunnel.WrongPassword();
        if (answer.StatusCode is not (502 or 503 or 504)) return;

        // Either can say so; a proxy that does not reach the site opens no tunnel to it either
        var site = new DnsEndPoint(visit.Url.IdnHost, visit.Url.Port);
        await using var tunnel = await network.DialAsync(site, visit.Egress, cancellationToken);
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

        return await bodies.ReadAsync(stream, limit, cancellationToken);
    }
}
