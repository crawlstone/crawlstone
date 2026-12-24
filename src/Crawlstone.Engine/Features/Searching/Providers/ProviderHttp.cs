using System.Net;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>What every adapter does alike: send, tell the failure apart, read the JSON.</summary>
internal sealed class ProviderHttp(HttpClient client)
{
    // A page of hits is some hundred kilobytes
    public const int MaxAnswerBytes = 8 * 1_024 * 1_024;

    public async Task<TAnswer> SendAsync<TAnswer>(
        HttpRequestMessage request,
        Func<HttpResponseMessage, CancellationToken, Task<SearchProviderException?>> classify,
        CancellationToken cancellationToken) where TAnswer : class
    {
        using var response = await SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var failure = await classify(response, cancellationToken);
            throw failure ?? FailureOf(response);
        }

        return await ReadAsync<TAnswer>(response, cancellationToken);
    }

    public static Task<SearchProviderException?> NothingSpecial(
        HttpResponseMessage response, CancellationToken cancellationToken) =>
        Task.FromResult<SearchProviderException?>(null);

    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
            when (exception.HttpRequestError is HttpRequestError.ConfigurationLimitExceeded)
        {
            throw new SearchProviderException(SearchFailureReason.BadResponse, "answered too much", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new SearchProviderException(SearchFailureReason.Unavailable, "could not be reached", exception);
        }
    }

    private static SearchProviderException FailureOf(HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        const string Limited = "has reached its rate limit or quota";

        return status switch
        {
            429 => new(SearchFailureReason.RateLimited, Limited)
            {
                IsThrottled = true,
                RetryAfter = response.Headers.RetryAfter
            },

            402 => new(SearchFailureReason.RateLimited, Limited),
            400 => new(SearchFailureReason.BadResponse, "answered with the status 400")
            {
                IsRefusedQuery = true
            },

            401 or 403 => new(SearchFailureReason.Unauthorized, "refused the API key"),

            >= 500 => new(SearchFailureReason.Unavailable, $"answered with the error {status}"),

            _ => new(SearchFailureReason.BadResponse, $"answered with the status {status}")
        };
    }

    private static async Task<TAnswer> ReadAsync<TAnswer>(
        HttpResponseMessage response, CancellationToken cancellationToken) where TAnswer : class
    {
        const string Unreadable = "answered with something Crawlstone can't read";

        try
        {
            var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            var answer = await JsonSerializer.DeserializeAsync<TAnswer>(body, cancellationToken: cancellationToken);

            return answer ?? throw new SearchProviderException(SearchFailureReason.BadResponse, Unreadable);
        }
        catch (JsonException exception)
        {
            throw new SearchProviderException(SearchFailureReason.BadResponse, Unreadable, exception);
        }
    }
}
