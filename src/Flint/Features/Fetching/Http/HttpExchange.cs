using System.Net;
using Flint.Features.Fetching.Politeness;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>One request and its answer, whose connection is given back on every path.</summary>
internal sealed class HttpExchange(
    HttpEgressPool pool, EgressNetwork network, RequestHeaders headers, BodyReader bodies, HostGate gate,
    RetryAfter retryAfter)
{
    private readonly CarriedAnswers _carried = new(network);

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
        SendAsync(visit, version, pool.Logins.HasAsked(visit), cancellationToken);

    private async Task<HttpAnswer> SendAsync(
        HttpVisit visit, Version version, bool logsIn, CancellationToken cancellationToken)
    {
        using var message = CreateMessage(visit, version);
        using var egress = pool.Rent(visit.Egress, visit.SkipTls, logsIn);
        using var response = await AskAsync(egress, message, visit, cancellationToken);

        var answer = HttpAnswer.Of(visit.Url, response, []);
        if (!logsIn && await pool.Logins.IsAskedForAsync(visit, answer, cancellationToken))
        {
            response.Dispose();
            return await SendAsync(visit, version, logsIn: true, cancellationToken);
        }

        await _carried.EnsureOfSiteAsync(visit, answer, logsIn, cancellationToken);
        CloseGateWhenAsked(answer);
        if (answer.Location is not null) return answer;
        if (visit.Purpose is FetchPurpose.Page) MediaTypes.EnsureReadable(answer.ContentType);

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
