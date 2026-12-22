using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Flint.Features.Jobs.Events;
using Flint.Features.Scraping;
using Flint.Features.Scraping.Requests;
using Flint.Infrastructure.Errors;
using Flint.Infrastructure.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Flint.Features.Jobs.Requests;

/// <summary>
/// A request on its way into a job's events and back. An event never holds a secret in clear, and headers, typed text
/// and scripts can be some: the readable form is without them, the whole request is encrypted.
/// </summary>
public sealed class JobRequests(IDataProtectionProvider dataProtection)
{
    private static readonly Uri AnyPage = new("https://example.org/");

    private readonly IDataProtector _protector = dataProtection.CreateProtector("Flint.Jobs");

    /// <summary>The start of a batch, without its addresses. Refuses what Postgres can't store.</summary>
    public JobStarted Seal(BatchRequest request, BatchUrls urls, Guid? keyId)
    {
        var withoutUrls = request with
        {
            Urls = []
        };

        var json = JsonSerializer.Serialize(withoutUrls, FlintJson.Options);
        BatchRules.EnsureStorable(json);

        return new JobStarted(
            Kind: JobKind.Batch,
            Url: null,
            Host: urls.Pages.FirstOrDefault()?.Url.IdnHost,
            Request: Redacted(json, request.Scrape),
            ProtectedRequest: _protector.Protect(json),
            KeyId: keyId);
    }

    /// <summary>What every page of the job is scraped with. Fails with `internal` when the key to it is lost.</summary>
    public ScrapeOptions OptionsOf(Job job) =>
        job.Kind switch
        {
            JobKind.Batch => Open<BatchRequest>(job).Scrape,
            _ => throw new ArgumentOutOfRangeException(nameof(job), job.Kind, null)
        };

    /// <summary>The request as it was sent, its secrets included.</summary>
    public TRequest Open<TRequest>(Job job)
    {
        try
        {
            var json = _protector.Unprotect(job.ProtectedRequest);
            return JsonSerializer.Deserialize<TRequest>(json, FlintJson.Options)!;
        }
        catch (CryptographicException exception)
        {
            throw new FlintException(
                new FlintError(ErrorCode.Internal, "The request of this job can't be read anymore."), exception);
        }
    }

    /// <summary>From the readable form, so a job comes to its end even when the key is lost.</summary>
    public static int? ConcurrencyOf(Job job) =>
        job.Request.TryGetProperty("concurrency", out var concurrency)
            ? concurrency.GetInt32()
            : null;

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
