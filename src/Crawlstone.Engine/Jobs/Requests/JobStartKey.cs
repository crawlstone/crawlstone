using System.Security.Cryptography;
using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Requests;

/// <summary>
/// What marks a start as the repeat of an earlier one by the same caller, which gets that one's job.
/// </summary>
/// <param name="Value">The idempotency key.</param>
/// <param name="Lifetime">How long a repeat gets the same job.</param>
public sealed record JobStartKey(string Value, TimeSpan Lifetime)
{
    private static readonly TimeSpan HeaderLifetime = TimeSpan.FromHours(24);

    /// <summary>
    /// What tells two requests apart when their own form does not, <c>null</c> to compare the requests.
    /// </summary>
    public string? BodyHash { get; init; }

    /// <summary>
    /// Whether the key is made up from the request, so that a cancelled job is started again.
    /// </summary>
    public bool IsGuess { get; init; }

    /// <summary>
    /// The key of an <c>X-Idempotency-Key</c> header, <c>null</c> without one.
    /// </summary>
    public static JobStartKey? FromHeader(string? header) =>
        string.IsNullOrWhiteSpace(header)
            ? null
            : new JobStartKey(header, HeaderLifetime);

    /// <summary>
    /// The id of the <see cref="JobStartFingerprint"/>; another caller's equal key gives another id.
    /// </summary>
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
