using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Jobs.Webhooks;

// Sends the way pages go, so every address is checked; follows no redirect and reads only the status
internal sealed class WebhookClient(
    HttpEgressPool pool, EgressNetwork network, NetworkClock clock, IOptionsMonitor<WebhooksOptions> options)
    : IWebhookAddresses
{
    public const string SignatureHeader = "X-Crawlstone-Signature";

    public const string CompatSignatureHeader = "X-Firecrawl-Signature";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private const string UserAgent = "Crawlstone-Webhooks/1.0";

    internal const string HttpsOnly = "The settings allow webhooks to https addresses only.";

    internal const string NoSecret = "Crawlstone has no secret to sign the webhooks with.";

    public async Task EnsureAllowedAsync(Uri url, CancellationToken cancellationToken)
    {
        using var deadline = new Deadline(Timeout, clock, cancellationToken);
        if (IsRefusedScheme(url))
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.BlockedAddress, HttpsOnly));

        try
        {
            await network.EnsureAllowedAsync(url, Egress.Direct, deadline.Token);
        }
        catch (CrawlstoneException exception) when (exception.Error.Code is not ErrorCode.BlockedAddress)
        {
            // Each delivery asks again
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            // Here too
        }
    }

    public async Task<WebhookResult> SendAsync(
        JobWebhook webhook, JobFacade facade, Guid? keyId, byte[] body, CancellationToken cancellationToken)
    {
        // Crawlstone's own problems, so the receiver must not count as silent for them
        var secret = SecretFor(keyId);
        if (IsRefusedScheme(webhook.Url)) return WebhookResult.Unsent(HttpsOnly);
        if (secret is null) return WebhookResult.Unsigned(NoSecret);

        var start = clock.Now;
        using var span = JobsTelemetry.StartWebhook(webhook.Url);
        using var deadline = new Deadline(Timeout, clock, cancellationToken);

        try
        {
            await network.EnsureAllowedAsync(webhook.Url, Egress.Direct, deadline.Token);
            var statusCode = await PostAsync(() => MessageOf(webhook, facade, body, secret), deadline.Token);

            return WebhookResult.Answered(statusCode, clock.Since(start));
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            var error = $"The receiver gave no answer within {Timeout.TotalSeconds:0} seconds.";
            return WebhookResult.Unanswered(error, clock.Since(start));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // A connect timeout too, which the handler throws as a cancellation. The message names the host at most
            var failure = NetworkFailures.Translate(exception, webhook.Url);
            return WebhookResult.Unanswered(failure.Error.Message, clock.Since(start));
        }
    }

    // Never the main secret for a key that should have its own: its receiver would take what others can sign too
    private string? SecretFor(Guid? keyId)
    {
        var current = options.CurrentValue;
        if (current.SecretPerKey && keyId is { } key) return WebhookSecret.Of(current.SigningSecret, key);

        return current.SigningSecret.Length == 0
            ? null
            : current.SigningSecret;
    }

    private bool IsRefusedScheme(Uri url) => url.Scheme != Uri.UriSchemeHttps && !options.CurrentValue.AllowHttp;

    // A receiver may close a connection without saying so, which shows only once the next event was sent on it
    private async Task<int> PostAsync(Func<HttpRequestMessage> write, CancellationToken cancellationToken)
    {
        using var message = write();
        var mark = DialMark.On(message);

        try
        {
            using var shared = pool.Rent(Egress.Direct, skipTls: false);
            return await PostAsync(shared, message, cancellationToken);
        }
        catch (HttpRequestException exception) when (!mark.HasDialed && HasBrokenOff(exception))
        {
            using var again = write();
            using var alone = pool.RentAlone(Egress.Direct, skipTls: false);
            return await PostAsync(alone, again, cancellationToken);
        }
    }

    // While the event was sent, or before the answer came
    private static bool HasBrokenOff(HttpRequestException exception) =>
        exception.HttpRequestError is HttpRequestError.ResponseEnded
        || exception is { HttpRequestError: HttpRequestError.Unknown, InnerException: IOException };

    private static async Task<int> PostAsync(
        HttpEgress egress, HttpRequestMessage message, CancellationToken cancellationToken)
    {
        // At the headers: whatever follows them is not for Crawlstone
        using var response = await egress.SendAsync(message, cancellationToken);

        return (int)response.StatusCode;
    }

    private static HttpRequestMessage MessageOf(JobWebhook webhook, JobFacade facade, byte[] body, string secret)
    {
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json", "utf-8");

        var message = new HttpRequestMessage(HttpMethod.Post, webhook.Url)
        {
            Content = content
        };

        foreach (var (name, value) in webhook.Headers)
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }

        if (!message.Headers.Contains("User-Agent")) message.Headers.TryAddWithoutValidation("User-Agent", UserAgent);

        var signature = SignatureOf(body, secret);
        message.Headers.Add(SignatureHeader, signature);
        if (facade is JobFacade.Compat) message.Headers.Add(CompatSignatureHeader, signature);

        return message;
    }

    // An empty secret signs too, and anyone could do the same
    private static string SignatureOf(byte[] body, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);

        return $"sha256={Convert.ToHexStringLower(hash)}";
    }
}
