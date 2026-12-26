using System.Diagnostics.CodeAnalysis;
using System.Threading.RateLimiting;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// The limiter's answer: go on, or come back after <c>wait</c>.
/// </summary>
// It holds nothing, so nothing can leak
public sealed class RequestLease(TimeSpan wait) : RateLimitLease
{
    public static readonly RequestLease Granted = new(TimeSpan.Zero);

    public override bool IsAcquired => wait == TimeSpan.Zero;

    public override IEnumerable<string> MetadataNames => IsAcquired ? [] : [MetadataName.RetryAfter.Name];

    public override bool TryGetMetadata(string metadataName, [NotNullWhen(true)] out object? metadata)
    {
        var isRetryAfter = !IsAcquired && metadataName == MetadataName.RetryAfter.Name;
        metadata = isRetryAfter ? wait : null;

        return isRetryAfter;
    }
}
