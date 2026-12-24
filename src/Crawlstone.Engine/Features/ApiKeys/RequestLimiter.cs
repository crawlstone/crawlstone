using System.Threading.RateLimiting;
using Crawlstone.Engine.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// Limits each key's requests per minute on this instance. The rate limiting middleware asks it after the
/// authorization, so only a valid key ever gets a bucket. The framework's own token bucket reads the real clock.
/// </summary>
public sealed class RequestLimiter(IOptionsMonitor<LimitsOptions> limits, TimeProvider time)
    : PartitionedRateLimiter<HttpContext>
{
    private readonly Lock _changing = new();

    private readonly long _start = time.GetTimestamp();

    private readonly Dictionary<(Guid KeyId, bool IsStatus), RequestBucket> _buckets = [];

    internal int BucketCount
    {
        get
        {
            lock (_changing) return _buckets.Count;
        }
    }

    public RequestAllowance AllowanceOf(PresentedKey key) => AllowanceOf(key, isStatus: false);

    public RequestAllowance StatusAllowanceOf(PresentedKey key) => AllowanceOf(key, isStatus: true);

    public override RateLimiterStatistics? GetStatistics(HttpContext resource) => null;

    protected override RateLimitLease AttemptAcquireCore(HttpContext resource, int permitCount)
    {
        if (resource.User.Key is not { } key || IsOpen(resource)) return RequestLease.Granted;

        lock (_changing)
        {
            var now = Now();
            var wait = BucketOf(key, IsStatus(resource), now).Take(now);

            return wait > TimeSpan.Zero
                ? new RequestLease(wait)
                : RequestLease.Granted;
        }
    }

    // Never waits: a caller over its limit is told when to come back
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(
        HttpContext resource, int permitCount, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AttemptAcquireCore(resource, permitCount));

    private RequestAllowance AllowanceOf(PresentedKey key, bool isStatus)
    {
        lock (_changing)
        {
            var now = Now();
            var bucket = BucketOf(key, isStatus, now);
            var remaining = bucket.RemainingAt(now);

            return new RequestAllowance(bucket.PerMinute, bucket.PerMinute - remaining, remaining);
        }
    }

    // A changed limit starts a new bucket, so it applies to the next request
    private RequestBucket BucketOf(PresentedKey key, bool isStatus, TimeSpan now)
    {
        var limit = LimitOf(key, isStatus);
        if (_buckets.TryGetValue((key.Id, isStatus), out var known) && known.PerMinute == limit) return known;

        RemoveUnused(now);

        return _buckets[(key.Id, isStatus)] = new RequestBucket(limit);
    }

    // A full bucket is as good as none, so keys nobody uses anymore leave nothing behind
    private void RemoveUnused(TimeSpan now)
    {
        foreach (var (key, bucket) in _buckets)
        {
            if (bucket.IsFullAt(now)) _buckets.Remove(key);
        }
    }

    private int LimitOf(PresentedKey key, bool isStatus) =>
        isStatus
            ? limits.CurrentValue.StatusRequestsPerMinute
            : key.RequestsPerMinute ?? limits.CurrentValue.RequestsPerMinute;

    private TimeSpan Now() => time.GetElapsedTime(_start);

    // What answers without a key costs none
    private static bool IsOpen(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

    private static bool IsStatus(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<StatusRequestAttribute>() is not null;
}
