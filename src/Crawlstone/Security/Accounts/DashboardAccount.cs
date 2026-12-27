using Crawlstone.Security.SignIn;

namespace Crawlstone.Security.Accounts;

/// <summary>
/// Somebody who has signed in to the dashboard: the local admin, or a person of the identity provider.
/// </summary>
public sealed record DashboardAccount
{
    /// <summary>
    /// The id of the one account with a password.
    /// </summary>
    public const string AdminId = ISessionAccounts.LocalAdminId;

    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>
    /// Changes with the password and the second factor; a session that holds an older one has ended.
    /// </summary>
    public required string Stamp { get; init; }

    /// <summary>
    /// The hash of the local admin's password, <c>null</c> for a person of the provider.
    /// </summary>
    public string? PasswordHash { get; init; }

    /// <summary>
    /// The encrypted key of the local admin's authenticator app, <c>null</c> while the second factor is off.
    /// </summary>
    public string? ProtectedKey { get; init; }

    /// <summary>
    /// The hashes of the recovery codes that are left.
    /// </summary>
    public IReadOnlyList<string> RecoveryHashes { get; init; } = [];

    /// <summary>
    /// The time step of the last code taken, so that none counts twice.
    /// </summary>
    public long LastStep { get; init; }

    /// <summary>
    /// The wrong codes in a row.
    /// </summary>
    public int WrongCodes { get; init; }

    /// <summary>
    /// Until when no code is taken, after too many wrong ones.
    /// </summary>
    public DateTimeOffset? LockedUntil { get; init; }

    public bool HasSecondFactor() => ProtectedKey is not null;
}
