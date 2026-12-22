using System.Security.Cryptography;
using System.Text;
using Flint.Features.Jobs;
using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Flint.Tests.Features.Jobs.Support;

// A page of the test site that takes a job's events, keeps them and answers as told
public sealed class WebhookReceiver
{
    private readonly Lock _changing = new();

    private readonly List<ReceivedWebhook> _received = [];

    private readonly SemaphoreSlim _arrived = new(0);

    public WebhookReceiver(SiteHost host, string path = "/hook")
    {
        Url = host.Url(path);
        host.Answer(path, TakeAsync);
    }

    public RequestDelegate Answer { get; set; } = SiteAnswers.Status(204);

    public Uri Url { get; }

    public JobWebhook Webhook =>
        new()
        {
            Url = Url
        };

    public IReadOnlyList<ReceivedWebhook> Received
    {
        get
        {
            lock (_changing) return [.. _received];
        }
    }

    public IReadOnlyList<string> Types => [.. Received.Select(webhook => webhook.Type)];

    public static string SignatureOf(string body, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body));

        return $"sha256={Convert.ToHexStringLower(hash)}";
    }

    public async Task<IReadOnlyList<ReceivedWebhook>> WaitForAsync(int count, CancellationToken cancellationToken)
    {
        while (Received.Count < count)
        {
            var hasArrived = await _arrived.WaitAsync(Timeouts.Tracked, cancellationToken);
            hasArrived.Should().BeTrue("{0} events are on their way, and {1} came", count, Received.Count);
        }

        return Received;
    }

    private async Task TakeAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var headers = context.Request.Headers.ToDictionary(
            header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        lock (_changing) _received.Add(new ReceivedWebhook(body, headers));
        _arrived.Release();
        await Answer(context);
    }
}
