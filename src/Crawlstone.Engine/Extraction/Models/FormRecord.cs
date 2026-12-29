namespace Crawlstone.Engine.Extraction.Models;

// Whether a provider takes one form of a request, as far as it has shown
internal sealed class FormRecord(TimeProvider time)
{
    // One odd schema right after the start may have been to blame, so a refusal is not for good
    private static readonly TimeSpan RefusalLifetime = TimeSpan.FromHours(1);

    private volatile bool _isTaken;

    private long _refusedAt;

    public bool IsTaken => _isTaken;

    public bool IsRefused =>
        !_isTaken
        && Interlocked.Read(ref _refusedAt) is > 0 and var refusedAt
        && time.GetElapsedTime(refusedAt) < RefusalLifetime;

    // For good: a later refusal is about that one request
    public void Taken() => _isTaken = true;

    public void Refused() => Interlocked.Exchange(ref _refusedAt, time.GetTimestamp());
}
