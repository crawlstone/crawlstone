using Crawlstone.Engine.ApiKeys.Events;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.ApiKeys.Usage;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using FluentValidation;
using Marten;

namespace Crawlstone.Engine.ApiKeys;

/// <summary>
/// The one way to change keys, in force for the next request on every instance.
/// A change takes the key as the caller saw it, and is refused when somebody else changed that part meanwhile.
/// A refusal is a <c>CrawlstoneException</c>.
/// </summary>
// No Wolverine commands: what issuing and rotating answer holds the secret, which a queue would store in clear
public sealed class ApiKeyAdministration(
    ApiKeyStorage storage,
    Ids ids,
    TimeProvider time,
    ILiveFeed live,
    IValidator<IssueApiKey> issueRules,
    IValidator<RotateApiKey> rotateRules,
    ILogger<ApiKeyAdministration> logger)
{
    /// <summary>
    /// The live feed topic that tells of every saved change.
    /// </summary>
    public const string LiveTopic = "api-keys";

    /// <summary>
    /// How long the old secret works after a rotation, unless the member picks another time.
    /// </summary>
    public static readonly TimeSpan DefaultGrace = TimeSpan.FromHours(24);

    /// <summary>
    /// Lists every key with its use, the newest first.
    /// </summary>
    public Task<IReadOnlyList<ApiKeyOverview>> ListAsync(CancellationToken cancellationToken) =>
        storage.ListAsync(cancellationToken);

    /// <summary>
    /// Lists those of these keys that there are, with their use, the newest first; an empty set lists none.
    /// </summary>
    public Task<IReadOnlyList<ApiKeyOverview>> ListAsync(
        IReadOnlyCollection<Guid> keyIds, CancellationToken cancellationToken) =>
        storage.ListAsync(keyIds, cancellationToken);

    /// <summary>
    /// Makes a key; its secret is in the result and nowhere else.
    /// </summary>
    public Task<IssuedApiKey> IssueAsync(IssueApiKey request, Caller by, CancellationToken cancellationToken) =>
        IssueAsync(request, by, backdatedTo: null, cancellationToken);

    // Demo data alone backdates: the key counts as issued then, so it may have ended since
    internal async Task<IssuedApiKey> IssueAsync(
        IssueApiKey request, Caller by, DateTimeOffset? backdatedTo, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        Check(request with { Name = name }, backdatedTo ?? time.GetUtcNow());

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

        // A time of its own stays, every other event is stamped as it is saved
        var stamped = session.Events.BuildEvent(issued);
        if (backdatedTo is { } moment) stamped.Timestamp = moment;

        session.Events.StartStream<ApiKey>(id, stamped);
        await storage.SaveAsync(session, id, secret, cancellationToken);
        Tell();
        logger.LogInformation("Issued the API key {KeyId}", id);

        return new IssuedApiKey(id, name, secret);
    }

    public async Task RenameAsync(ApiKey seen, string name, Caller by, CancellationToken cancellationToken)
    {
        var newName = name.Trim();
        Check(new IssueApiKey(newName), time.GetUtcNow());

        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, seen.Id, cancellationToken);
        var key = Unrevoked(stream.Aggregate!);
        if (key.Name == newName) return;
        if (key.Name != seen.Name)
            throw Refused($"Someone renamed it to {key.Name} in the meantime. Rename it again to replace their name.");

        await storage.CheckNameIsFreeAsync(session, newName, seen.Id, cancellationToken);
        stream.AppendOne(new ApiKeyRenamed(key.Name, newName));
        await SaveAndTellAsync(session, cancellationToken);
    }

    /// <summary>
    /// Sets the requests per minute of a key, <c>null</c> for the setting's.
    /// </summary>
    public async Task ChangeLimitAsync(ApiKey seen, int? limit, Caller by, CancellationToken cancellationToken)
    {
        Check(new IssueApiKey(seen.Name, limit), time.GetUtcNow());

        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, seen.Id, cancellationToken);
        var key = Unrevoked(stream.Aggregate!);
        if (key.RequestsPerMinute == limit) return;
        if (key.RequestsPerMinute != seen.RequestsPerMinute)
        {
            var theirs = key.RequestsPerMinute is { } perMinute ? $"{perMinute} per minute" : "the default";
            throw Refused($"Someone changed the limit to {theirs} in the meantime. Change it again to replace it.");
        }

        stream.AppendOne(new ApiKeyLimitChanged(key.RequestsPerMinute, limit));
        await SaveAndTellAsync(session, cancellationToken);
    }

    // A changed field has the rules it had when the key was issued
    private void Check(IssueApiKey request, DateTimeOffset now) =>
        issueRules.ValidateOrRefuse(IssueApiKeyValidator.AsOf(request, now));

    /// <summary>
    /// Gives the key a new secret while the old one works for <paramref name="grace"/> more.
    /// An old secret that an earlier rotation left working stops at once.
    /// </summary>
    public async Task<IssuedApiKey> RotateAsync(
        ApiKey seen, TimeSpan grace, Caller by, CancellationToken cancellationToken)
    {
        rotateRules.ValidateOrRefuse(new RotateApiKey(grace));

        var id = seen.Id;
        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, id, cancellationToken);
        var key = Unrevoked(stream.Aggregate!);
        // The other one may hold a new secret that nobody could show them again
        if (key.Hash != seen.Hash)
            throw Refused("Someone rotated this key in the meantime. Rotate it again to replace their new key.");

        var now = time.GetUtcNow();
        if (!key.IsActiveAt(now)) throw Refused("The key has expired, so a new secret would not work either.");

        var secret = ApiKeySecret.Create();
        var oldExpiresAt = EndOfOldSecret(key, now, grace);
        stream.AppendOne(new ApiKeyRotated(secret.Hash, secret.LastFour, oldExpiresAt));
        await storage.SaveAsync(session, id, secret, cancellationToken);
        Tell();
        logger.LogInformation("Rotated the API key {KeyId}", id);

        return new IssuedApiKey(id, key.Name, secret, oldExpiresAt);
    }

    /// <summary>
    /// Ends the key for good, with both its secrets during a rotation.
    /// Repeating it is fine.
    /// </summary>
    public async Task RevokeAsync(ApiKey seen, Caller by, CancellationToken cancellationToken)
    {
        var id = seen.Id;
        await using var session = storage.OpenChange(by.Name);
        var stream = await storage.LockAsync(session, id, cancellationToken);
        var key = stream.Aggregate!;
        if (key.RevokedAt is not null) return;
        if (key.Hash != seen.Hash)
            throw Refused("Someone rotated this key in the meantime. Revoke it again to end their new key too.");

        stream.AppendOne(new ApiKeyRevoked());
        await SaveAndTellAsync(session, cancellationToken);
        logger.LogInformation("Revoked the API key {KeyId}", id);
    }

    // A save can fail after its commit, on a lost reply or a cancellation: one update too many is harmless
    private async Task SaveAndTellAsync(IDocumentSession session, CancellationToken cancellationToken)
    {
        try
        {
            await storage.SaveAsync(session, cancellationToken);
        }
        catch (Exception exception) when (exception is not CrawlstoneException)
        {
            Tell();
            throw;
        }

        Tell();
    }

    private void Tell() => live.Publish(new LiveUpdate(LiveTopic));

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

    private static CrawlstoneException Refused(string message) =>
        new(new CrawlstoneError(ErrorCode.InvalidRequest, message));
}
