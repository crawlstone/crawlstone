using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.DemoData;

namespace Crawlstone.Engine.Features.ApiKeys.Demo;

/// <summary>
/// Three keys in the states only time or a change brings about: rotated with the old secret still working, revoked and
/// expired. Their secrets are dropped where they are made, so nobody can call with one.
/// </summary>
internal sealed class ApiKeysDemoData(ApiKeyAdministration keys, TimeProvider time) : IDemoData
{
    public const string Rotated = "Weekly report";

    public const string Revoked = "Old laptop";

    public const string Expired = "Spring campaign";

    private static readonly Caller By = new(CallerKind.User, null, "Demo data");

    private static readonly TimeSpan ExpiredSince = TimeSpan.FromDays(7);

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var existing = await keys.ListAsync(cancellationToken);
        var names = existing
            .Select(overview => overview.Key.Name)
            .ToHashSet();

        if (!names.Contains(Rotated)) await SeedRotatedAsync(cancellationToken);
        if (!names.Contains(Revoked)) await SeedRevokedAsync(cancellationToken);
        if (!names.Contains(Expired)) await SeedExpiredAsync(cancellationToken);
    }

    // The longest grace, so the old secret still works for weeks
    private async Task SeedRotatedAsync(CancellationToken cancellationToken)
    {
        var key = await IssueAsync(Rotated, cancellationToken);
        await keys.RotateAsync(key, ApiKeyRules.MaxGrace, By, cancellationToken);
    }

    private async Task SeedRevokedAsync(CancellationToken cancellationToken)
    {
        var key = await IssueAsync(Revoked, cancellationToken);
        await keys.RevokeAsync(key, By, cancellationToken);
    }

    // No key can be issued already expired, so this one is issued back when its end was still ahead
    private async Task SeedExpiredAsync(CancellationToken cancellationToken)
    {
        var end = time.GetUtcNow() - ExpiredSince;
        var request = new IssueApiKey(Expired, ExpiresAt: end);

        await keys.IssueAsync(request, By, backdatedTo: end - ExpiredSince, cancellationToken);
    }

    private async Task<ApiKey> IssueAsync(string name, CancellationToken cancellationToken)
    {
        var issued = await keys.IssueAsync(new IssueApiKey(name), By, cancellationToken);
        var all = await keys.ListAsync(cancellationToken);

        return all.Single(overview => overview.Key.Id == issued.Id).Key;
    }
}
