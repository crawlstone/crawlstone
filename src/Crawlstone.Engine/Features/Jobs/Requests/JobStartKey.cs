using System.Security.Cryptography;
using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>
/// What makes a start the repetition of an earlier one by the same caller: within `Lifetime` it gets that one's job.
/// </summary>
public sealed record JobStartKey(string Value, TimeSpan Lifetime)
{
    private static readonly TimeSpan HeaderLifetime = TimeSpan.FromHours(24);

    // What tells two requests apart when their own form does not; without it the request itself is taken
    public string? BodyHash { get; init; }

    // Made up from the request: whoever starts again what was cancelled wants it to run
    public bool IsGuess { get; init; }

    /// <summary>From the `X-Idempotency-Key` of a request, null without one.</summary>
    public static JobStartKey? FromHeader(string? header) =>
        string.IsNullOrWhiteSpace(header)
            ? null
            : new JobStartKey(header, HeaderLifetime);

    /// <summary>The id of the fingerprint; another caller's equal key is another one.</summary>
    public string IdFor(Caller caller, JobKind kind)
    {
        // A key can be renamed
        var who = caller.KeyId?.ToString() ?? caller.Name;

        return HashOf(new[] { who, kind.ToString(), Value });
    }

    public static string BodyHashOf<TRequest>(TRequest request) => HashOf(request);

    private static string HashOf<TValue>(TValue value)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, CrawlstoneJson.Options);

        return Convert.ToHexStringLower(SHA256.HashData(json));
    }
}
