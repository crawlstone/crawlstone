using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Flint.Infrastructure.Persistence;

namespace Flint.Features.ApiKeys;

/// <summary>
/// The one way to change keys, in force for the next request on every instance. A refusal is a `FlintException`. No
/// Wolverine commands: what issuing and rotating answer holds the secret, which a queue would store in clear.
/// </summary>
public sealed class ApiKeyAdministration(
    ApiKeyStorage storage, Ids ids, TimeProvider time, ILogger<ApiKeyAdministration> logger)
{
    // How long the old secret works after a rotation, unless the member picks another time
    public static readonly TimeSpan DefaultGrace = TimeSpan.FromHours(24);

    /// <summary>Every key with its use, the newest first.</summary>
    public Task<IReadOnlyList<ApiKeyOverview>> ListAsync(CancellationToken cancellationToken) =>
        storage.ListAsync(cancellationToken);

    /// <summary>Makes a key. Its secret is in the result and nowhere else.</summary>
    public async Task<IssuedApiKey> IssueAsync(IssueApiKey request, Caller by, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        ApiKeyRules.Check(request with { Name = name }, time.GetUtcNow());

        var id = ids.New();
        await using var session = storage.OpenChange(by.Name);
        await storage.CheckNameIsFreeAsync(session, name, id, cancellationToken);

        var secret = ApiKeySecret.Create();
        var issued = new ApiKeyIssued(
            Name: name,
            Hash: secret.Hash,
            LastFour: secret.LastFour,
            RequestsPerMinute: request.RequestsPerMinute,
            ExpiresAt: request.ExpiresAt);

        session.Events.StartStream<ApiKey>(id, issued);
        await storage.SaveAsync(session, id, secret, cancellationToken);
        logger.LogInformation("Issued the API key {KeyId}", id);

        return new IssuedApiKey(id, name, secret);
    }

    public async Task RenameAsync(Guid id, string name, Caller by, CancellationToken cancellationToken)
    {
        var newName = name.Trim();
        ApiKeyRules.CheckName(newName);

        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, id, cancellationToken);
        var key = Unrevoked(stream.Aggregate!);
        if (key.Name == newName) return;

        await storage.CheckNameIsFreeAsync(session, newName, id, cancellationToken);
        stream.AppendOne(new ApiKeyRenamed(key.Name, newName));
        await storage.SaveAsync(session, cancellationToken);
    }

    /// <summary>Requests per minute, or null for the setting's.</summary>
    public async Task ChangeLimitAsync(Guid id, int? limit, Caller by, CancellationToken cancellationToken)
    {
        ApiKeyRules.CheckLimit(limit);

        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, id, cancellationToken);
        var key = Unrevoked(stream.Aggregate!);
        if (key.RequestsPerMinute == limit) return;

        stream.AppendOne(new ApiKeyLimitChanged(key.RequestsPerMinute, limit));
        await storage.SaveAsync(session, cancellationToken);
    }

    /// <summary>
    /// Gives the key a new secret while the old one works for `grace` more. One that an earlier rotation left working
    /// stops at once.
    /// </summary>
    public async Task<IssuedApiKey> RotateAsync(
        Guid id, TimeSpan grace, Caller by, CancellationToken cancellationToken)
    {
        ApiKeyRules.CheckGrace(grace);

        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, id, cancellationToken);
        var key = Unrevoked(stream.Aggregate!);
        var now = time.GetUtcNow();
        if (!key.IsActiveAt(now)) throw Refused("The key has expired, so a new secret would not work either.");

        var secret = ApiKeySecret.Create();
        var oldExpiresAt = EndOfOldSecret(key, now, grace);
        stream.AppendOne(new ApiKeyRotated(secret.Hash, secret.LastFour, oldExpiresAt));
        await storage.SaveAsync(session, id, secret, cancellationToken);
        logger.LogInformation("Rotated the API key {KeyId}", id);

        return new IssuedApiKey(id, key.Name, secret, oldExpiresAt);
    }

    /// <summary>Ends the key for good, with both its secrets during a rotation. Repeating it is fine.</summary>
    public async Task RevokeAsync(Guid id, Caller by, CancellationToken cancellationToken)
    {
        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, id, cancellationToken);
        if (stream.Aggregate!.RevokedAt is not null) return;

        stream.AppendOne(new ApiKeyRevoked());
        await storage.SaveAsync(session, cancellationToken);
        logger.LogInformation("Revoked the API key {KeyId}", id);
    }

    private static ApiKey Unrevoked(ApiKey key) =>
        key.RevokedAt is null
            ? key
            : throw Refused("The key is revoked.");

    // Never past the key's own end; null without a grace
    private static DateTimeOffset? EndOfOldSecret(ApiKey key, DateTimeOffset now, TimeSpan grace)
    {
        if (grace == TimeSpan.Zero) return null;

        var end = now + grace;

        return key.ExpiresAt < end
            ? key.ExpiresAt
            : end;
    }

    private static FlintException Refused(string message) => new(new FlintError(ErrorCode.InvalidRequest, message));
}
