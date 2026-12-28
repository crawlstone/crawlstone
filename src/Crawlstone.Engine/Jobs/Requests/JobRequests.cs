using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape.Requests;
using Microsoft.AspNetCore.DataProtection;

namespace Crawlstone.Engine.Jobs.Requests;

// An event never holds a secret in clear: headers, typed text and scripts can be some
/// <summary>
/// Turns a request into what a job's events store, and back.
/// The stored request is readable without its secrets, and whole only when encrypted.
/// </summary>
public sealed class JobRequests(IDataProtectionProvider dataProtection)
{
    private static readonly Uri AnyPage = new("https://example.org/");

    private readonly IDataProtector _protector = dataProtection.CreateProtector("Crawlstone.Jobs");

    /// <summary>
    /// The start event of a crawl.
    /// Refuses what Postgres cannot store.
    /// </summary>
    public JobStarted Seal(CrawlRequest request, Guid? keyId, JobFacade facade = JobFacade.Native) =>
        Seal(JobKind.Crawl, request, request.Scrape, keyId) with
        {
            Url = request.Url,
            Host = request.Url.IdnHost,
            Facade = facade
        };

    /// <summary>
    /// The start event of a batch, without its addresses.
    /// Refuses what Postgres cannot store.
    /// </summary>
    public JobStarted Seal(
        BatchRequest request, BatchUrls urls, Guid? keyId, JobFacade facade = JobFacade.Native)
    {
        var withoutUrls = request with
        {
            Urls = []
        };

        return Seal(JobKind.Batch, withoutUrls, request.Scrape, keyId) with
        {
            Host = urls.Pages.FirstOrDefault()?.Url.IdnHost,
            Facade = facade
        };
    }

    /// <summary>
    /// How a page of the job is scraped.
    /// Fails with <c>internal</c> when the key to its request is lost.
    /// </summary>
    public ScrapeRequest RequestOf(Job job, Uri page) =>
        job.Kind switch
        {
            JobKind.Batch => Open<BatchRequest>(job).Scrape.For(page),
            JobKind.Crawl => RequestOf(Open<CrawlRequest>(job), page),
            _ => throw new ArgumentOutOfRangeException(nameof(job), job.Kind, null)
        };

    /// <summary>
    /// Where the job reports to, or null.
    /// Fails like <c>RequestOf</c>.
    /// </summary>
    public JobWebhook? WebhookOf(Job job) =>
        job.Kind switch
        {
            JobKind.Batch => Open<BatchRequest>(job).Webhook,
            JobKind.Crawl => Open<CrawlRequest>(job).Webhook,
            _ => throw new ArgumentOutOfRangeException(nameof(job), job.Kind, null)
        };

    /// <summary>
    /// The request as it was sent, its secrets included.
    /// </summary>
    public TRequest Open<TRequest>(Job job)
    {
        try
        {
            var json = _protector.Unprotect(job.ProtectedRequest);
            return JsonSerializer.Deserialize<TRequest>(json, CrawlstoneJson.Options)!;
        }
        catch (CryptographicException exception)
        {
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.Internal, "The request of this job can't be read anymore."), exception);
        }
    }

    // From the readable form, like the delay, so a job comes to its end even when the key is lost
    public static int? ConcurrencyOf(JsonElement request) =>
        DelayOf(request) > TimeSpan.Zero
            ? 1
            : NumberOf(request, "concurrency");

    /// <summary>
    /// How long the job rests between two pages.
    /// </summary>
    public static TimeSpan DelayOf(JsonElement request) => TimeSpan.FromMilliseconds(NumberOf(request, "delayMs") ?? 0);

    /// <summary>
    /// Whether the job has actions, which this page goes without since it is on another site.
    /// </summary>
    public static bool LeavesActionsOut(Job job, Uri page) =>
        job.Kind is JobKind.Crawl
        && HasActions(job.Request)
        && !IsMeantFor(page, job.Url!, HasSubdomains(job.Request));

    /// <summary>
    /// Whether what the caller sends to the site they named, or types there, may go to this page.
    /// </summary>
    public static bool IsMeantFor(Uri page, Uri named, bool withSubdomains)
    {
        var isSafe = page.Scheme == Uri.UriSchemeHttps || named.Scheme == Uri.UriSchemeHttp;

        return isSafe && new SiteRoot(named).Covers(page, withSubdomains);
    }

    private static bool HasActions(JsonElement request) =>
        request.TryGetProperty("scrape", out var scrape)
        && scrape.TryGetProperty("browser", out var browser)
        && browser.TryGetProperty("actions", out var actions)
        && actions.GetArrayLength() > 0;

    private static bool HasSubdomains(JsonElement request) =>
        request.TryGetProperty("subdomains", out var subdomains) && subdomains.GetBoolean();

    private static int? NumberOf(JsonElement request, string name) =>
        request.TryGetProperty(name, out var number)
            ? number.GetInt32()
            : null;

    // What the caller sends to the site or types there, a password maybe, is not for the others a crawl passes
    private static ScrapeRequest RequestOf(CrawlRequest crawl, Uri page)
    {
        var request = crawl.Scrape.For(page);
        if (IsMeantFor(page, crawl.Url, crawl.Subdomains)) return request;

        var options = request.Request with
        {
            Headers = new Dictionary<string, string>()
        };

        var browser = request.Browser with
        {
            Actions = []
        };

        return request with
        {
            Browser = browser,
            Request = options
        };
    }

    private JobStarted Seal<TRequest>(JobKind kind, TRequest request, ScrapeOptions options, Guid? keyId)
    {
        var json = JsonSerializer.Serialize(request, CrawlstoneJson.Options);
        JobRules.EnsureStorable(json);

        return new JobStarted(
            Kind: kind,
            Url: null,
            Host: null,
            Request: Redacted(json, options),
            ProtectedRequest: _protector.Protect(json),
            KeyId: keyId);
    }

    // The options as the request log keeps them. A webhook's address and headers are secrets too
    private static JsonElement Redacted(string json, ScrapeOptions options)
    {
        var request = JsonNode.Parse(json)!.AsObject();
        request.Remove("webhook");
        request.Remove("urls");
        request["scrape"] = JsonNode.Parse(LoggedOptions.Of(options.For(AnyPage)));

        return JsonSerializer.SerializeToElement(request);
    }
}
