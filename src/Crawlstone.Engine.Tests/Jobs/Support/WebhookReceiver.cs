using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// A page of the test site that takes a job's events, keeps them and answers as told
public sealed class WebhookReceiver
{
    private readonly Lock _changing = new();

    private readonly List<ReceivedWebhook> _received = [];

    private readonly List<SemaphoreSlim> _waiting = [];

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
        using var arrived = new SemaphoreSlim(0);
        lock (_changing) _waiting.Add(arrived);

        try
        {
            while (Received.Count < count)
            {
                var hasArrived = await arrived.WaitAsync(Timeouts.Tracked, cancellationToken);
                hasArrived.Should().BeTrue("{0} events are on their way, and {1} came", count, Received.Count);
            }

            return Received;
        }
        finally
        {
            lock (_changing) _waiting.Remove(arrived);
        }
    }

    // One page at a time, since events that wait together are sent at once and arrive in any order
    public Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> AfterItsEvents(
        Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> answer)
    {
        var asked = 0;

        return async (request, cancellationToken) =>
        {
            await WaitForAsync(Interlocked.Increment(ref asked), cancellationToken);
            return await answer(request, cancellationToken);
        };
    }

    private async Task TakeAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var headers = context.Request.Headers.ToDictionary(
            header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        lock (_changing)
        {
            _received.Add(new ReceivedWebhook(body, headers));

            foreach (var waiting in _waiting)
            {
                waiting.Release();
            }
        }

        await Answer(context);
    }
}
