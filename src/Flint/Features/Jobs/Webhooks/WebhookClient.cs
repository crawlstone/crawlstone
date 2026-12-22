using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Flint.Features.Fetching;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;
using OpenTelemetry;

namespace Flint.Features.Jobs.Webhooks;

/// <summary>
/// Sends one delivery on the way pages take, so every address it dials is checked. It follows no redirect and reads no
/// answer beyond its status.
/// </summary>
internal sealed class WebhookClient(
    HttpEgressPool pool, EgressNetwork network, NetworkClock clock, IOptionsMonitor<WebhooksOptions> options)
    : IWebhookAddresses
{
    public const string SignatureHeader = "X-Flint-Signature";

    public const string CompatSignatureHeader = "X-Firecrawl-Signature";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private const string UserAgent = "Flint-Webhooks/1.0";

    public async Task EnsureAllowedAsync(Uri url, CancellationToken cancellationToken)
    {
        using var deadline = new Deadline(Timeout, clock, cancellationToken);
        EnsureScheme(url);

        try
        {
            await network.EnsureAllowedAsync(url, Egress.Direct, deadline.Token);
        }
        catch (FlintException exception) when (exception.Error.Code is not ErrorCode.BlockedAddress)
        {
            // Each delivery asks again
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            // Here too
        }
    }

    public async Task<WebhookResult> SendAsync(
        JobWebhook webhook, JobFacade facade, byte[] body, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        using var span = JobsTelemetry.StartWebhook(webhook.Url);
        using var deadline = new Deadline(Timeout, clock, cancellationToken);

        // The client's own span would name the whole address, whose path is a password with some receivers
        using var silence = SuppressInstrumentationScope.Begin();

        try
        {
            EnsureScheme(webhook.Url);
            await network.EnsureAllowedAsync(webhook.Url, Egress.Direct, deadline.Token);
            var statusCode = await PostAsync(webhook, facade, body, deadline.Token);

            return WebhookResult.Answered(statusCode, clock.Since(start));
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            var error = $"The receiver gave no answer within {Timeout.TotalSeconds:0} seconds.";
            return WebhookResult.Unanswered(error, clock.Since(start));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Its message names the host at most
            var failure = NetworkFailures.Translate(exception, webhook.Url);
            return WebhookResult.Unanswered(failure.Error.Message, clock.Since(start));
        }
    }

    private void EnsureScheme(Uri url)
    {
        if (url.Scheme != Uri.UriSchemeHttps && !options.CurrentValue.AllowHttp)
            throw new FlintException(new FlintError(
                ErrorCode.BlockedAddress, "The settings allow webhooks to https addresses only."));
    }

    private async Task<int> PostAsync(
        JobWebhook webhook, JobFacade facade, byte[] body, CancellationToken cancellationToken)
    {
        using var egress = pool.Rent(Egress.Direct, skipTls: false);
        using var message = MessageOf(webhook, facade, body);

        // At the headers: whatever follows them is not for Flint
        using var response = await egress.SendAsync(message, cancellationToken);

        return (int)response.StatusCode;
    }

    private HttpRequestMessage MessageOf(JobWebhook webhook, JobFacade facade, byte[] body)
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

        var signature = SignatureOf(body);
        message.Headers.Add(SignatureHeader, signature);
        if (facade is JobFacade.Compat) message.Headers.Add(CompatSignatureHeader, signature);

        return message;
    }

    private string SignatureOf(byte[] body)
    {
        var secret = options.CurrentValue.SigningSecret;

        // An empty key signs too, and anyone could do the same
        if (secret.Length == 0)
            throw new FlintException(new FlintError(
                ErrorCode.Internal, "The secret that signs the webhooks is missing or can't be read."));

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);

        return $"sha256={Convert.ToHexStringLower(hash)}";
    }
}
