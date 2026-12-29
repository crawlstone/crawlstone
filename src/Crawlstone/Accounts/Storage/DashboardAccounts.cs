using System.Security.Cryptography;
using Crawlstone.Accounts.SecondFactor;
using JasperFx;
using Marten;
using Marten.Exceptions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Crawlstone.Accounts.Storage;

/// <summary>
/// The accounts in Postgres: the local admin's password and second factor, and who came from the provider.
/// </summary>
public sealed class DashboardAccounts(IDocumentStore store, IDataProtectionProvider dataProtection, TimeProvider time)
{
    private const int WrongCodesAllowed = 5;

    // At most 480 guesses a day for somebody who has the password, out of a million codes
    private static readonly TimeSpan LockTime = TimeSpan.FromMinutes(15);

    private static readonly PasswordHasher<DashboardAccount> Hasher = CreateHasher();

    private readonly IDataProtector _protector = dataProtection.CreateProtector("Crawlstone.Accounts");

    // One change at a time, or guesses sent together would all count as the first; there is one Crawlstone only
    private readonly SemaphoreSlim _changing = new(1, 1);

    public async Task<DashboardAccount?> FindAsync(string id, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        return await session.LoadAsync<DashboardAccount>(id, cancellationToken);
    }

    public async Task<bool> HasAnyAsync(CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        return await session.Query<DashboardAccount>().AnyAsync(cancellationToken);
    }

    /// <summary>
    /// Creates the local admin, or returns <c>null</c> when there is one.
    /// </summary>
    public Task<DashboardAccount?> CreateAdminAsync(
        string name, string password, CancellationToken cancellationToken) =>
        InsertAsync(NewAdmin(name.Trim(), password), cancellationToken);

    /// <summary>
    /// Finds the account of a person of the provider, and makes it at their first sign-in.
    /// </summary>
    public async Task<DashboardAccount> FindOrCreateAsync(string id, string name, CancellationToken cancellationToken)
    {
        var known = await FindAsync(id, cancellationToken);
        if (known is not null) return known;

        var created = await InsertAsync(NewAccount(id, name), cancellationToken);
        if (created is not null) return created;

        // A second sign-in of the same person came first
        await using var session = store.QuerySession();
        return await LoadAsync(session, id, cancellationToken);
    }

    /// <summary>
    /// The local admin if name and password are theirs, otherwise <c>null</c>.
    /// </summary>
    public async Task<DashboardAccount?> CheckPasswordAsync(
        string name, string password, CancellationToken cancellationToken)
    {
        var admin = await FindAsync(DashboardAccount.AdminId, cancellationToken);
        if (admin is null) return null;

        // Before the name, so the time an answer takes doesn't tell whether the name was right
        var isPassword = IsPassword(admin, password);
        var isName = string.Equals(admin.Name, name.Trim(), StringComparison.OrdinalIgnoreCase);

        return isPassword && isName
            ? admin
            : null;
    }

    /// <summary>
    /// Whether this is the account's password; nothing is where the account has none.
    /// </summary>
    public static bool IsPassword(DashboardAccount account, string password) =>
        account.PasswordHash is { } hash
        && Hasher.VerifyHashedPassword(account, hash, password) is not PasswordVerificationResult.Failed;

    /// <summary>
    /// Changes the local admin's password and ends their sessions; <c>false</c> when the current one is wrong.
    /// </summary>
    public Task<bool> ChangePasswordAsync(string current, string next, CancellationToken cancellationToken) =>
        ChangeAdminAsync(cancellationToken, admin =>
        {
            if (!IsPassword(admin, current)) return (admin, false);

            return (WithPassword(admin, next), true);
        });

    /// <summary>
    /// Turns the local admin's second factor on and ends their sessions; the caller has checked a code of the key.
    /// </summary>
    /// <returns>
    /// The recovery codes, which nobody can show again, or <c>null</c> when it was on already.
    /// </returns>
    public Task<IReadOnlyList<string>?> TurnOnAsync(AuthenticatorKey key, CancellationToken cancellationToken) =>
        ChangeAdminAsync<IReadOnlyList<string>?>(cancellationToken, admin =>
        {
            if (admin.HasSecondFactor()) return (admin, null);

            var codes = RecoveryCodes.Create();
            return (WithKey(admin, key, codes), codes);
        });

    /// <summary>
    /// Turns the local admin's second factor off and ends their sessions, given a right code.
    /// </summary>
    public Task<CodeOutcome> TurnOffAsync(string code, CancellationToken cancellationToken) =>
        ChangeAdminAsync(cancellationToken, admin =>
        {
            var (tried, outcome) = Try(admin, code);

            return outcome is CodeOutcome.Right
                ? (WithoutKey(tried), outcome)
                : (tried, outcome);
        });

    /// <summary>
    /// Takes a code of the authenticator app or a recovery code, each of them once.
    /// </summary>
    public Task<CodeOutcome> CheckCodeAsync(string code, CancellationToken cancellationToken) =>
        ChangeAdminAsync(cancellationToken, admin => Try(admin, code));

    /// <summary>
    /// Ends all sessions of an account; the fake admin has none.
    /// </summary>
    public async Task EndSessionsAsync(string id, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is null) return;

        await ChangeAsync(id, cancellationToken, account => (account with { Stamp = NewStamp() }, true));
    }

    /// <summary>
    /// Gives the local admin a new password, turns their second factor off and ends their sessions.
    /// Makes the admin where there is none.
    /// </summary>
    public async Task<(string Name, string Password)> ResetAsync(CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var known = await session.LoadAsync<DashboardAccount>(DashboardAccount.AdminId, cancellationToken);

        var password = RandomNumberGenerator.GetHexString(24, lowercase: true);
        var admin = NewAdmin(known?.Name ?? DashboardAccount.AdminId, password);

        session.Store(admin);
        await session.SaveChangesAsync(cancellationToken);

        return (admin.Name, password);
    }

    private (DashboardAccount Account, CodeOutcome Outcome) Try(DashboardAccount account, string code)
    {
        var now = time.GetUtcNow();
        if (account.LockedUntil > now) return (account, CodeOutcome.Locked);

        if (TakeRecoveryCode(account, code) is { } recovered) return (WithoutMistakes(recovered), CodeOutcome.Right);
        if (TakeAppCode(account, code, now) is { } proven) return (WithoutMistakes(proven), CodeOutcome.Right);

        return (WithMistake(account, now), CodeOutcome.Wrong);
    }

    private static DashboardAccount? TakeRecoveryCode(DashboardAccount account, string code)
    {
        var hash = RecoveryCodes.HashOf(code);
        if (!account.RecoveryHashes.Contains(hash)) return null;

        return account with
        {
            RecoveryHashes = [.. account.RecoveryHashes.Where(left => left != hash)]
        };
    }

    private DashboardAccount? TakeAppCode(DashboardAccount account, string code, DateTimeOffset now)
    {
        // Apps show the digits in two groups
        var digits = code.Replace(" ", "");
        var step = KeyOf(account)?.StepOf(digits, now);
        if (step is null || step <= account.LastStep) return null;

        return account with
        {
            LastStep = step.Value
        };
    }

    // Null too when the key ring that encrypted it is lost: a recovery code or the command still helps
    private AuthenticatorKey? KeyOf(DashboardAccount account)
    {
        if (account.ProtectedKey is null) return null;

        try
        {
            var bytes = _protector.Unprotect(Convert.FromBase64String(account.ProtectedKey));
            return new AuthenticatorKey(bytes);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static DashboardAccount WithoutMistakes(DashboardAccount account) =>
        account with
        {
            WrongCodes = 0,
            LockedUntil = null
        };

    private static DashboardAccount WithMistake(DashboardAccount account, DateTimeOffset now)
    {
        var wrong = account.WrongCodes + 1;
        var isLocked = wrong >= WrongCodesAllowed;

        return account with
        {
            WrongCodes = isLocked ? 0 : wrong,
            LockedUntil = isLocked ? now + LockTime : null
        };
    }

    private DashboardAccount WithKey(DashboardAccount account, AuthenticatorKey key, IReadOnlyList<string> codes)
    {
        var protectedKey = _protector.Protect(key.ToArray());

        return WithoutMistakes(account) with
        {
            Stamp = NewStamp(),
            ProtectedKey = Convert.ToBase64String(protectedKey),
            RecoveryHashes = [.. codes.Select(RecoveryCodes.HashOf)]
        };
    }

    private static DashboardAccount WithoutKey(DashboardAccount account) =>
        WithoutMistakes(account) with
        {
            Stamp = NewStamp(),
            ProtectedKey = null,
            RecoveryHashes = []
        };

    private static DashboardAccount WithPassword(DashboardAccount account, string password) =>
        account with
        {
            Stamp = NewStamp(),
            PasswordHash = Hasher.HashPassword(account, password)
        };

    private static DashboardAccount NewAdmin(string name, string password) =>
        WithPassword(NewAccount(DashboardAccount.AdminId, name), password);

    private static DashboardAccount NewAccount(string id, string name) =>
        new()
        {
            Id = id,
            Name = name,
            Stamp = NewStamp()
        };

    private static string NewStamp() => RandomNumberGenerator.GetHexString(32);

    // The rounds OWASP asks for with PBKDF2 and SHA-512; the framework's default is lower
    private static PasswordHasher<DashboardAccount> CreateHasher()
    {
        var options = new PasswordHasherOptions
        {
            IterationCount = 210_000
        };

        return new PasswordHasher<DashboardAccount>(MsOptions.Create(options));
    }

    private Task<TResult> ChangeAdminAsync<TResult>(
        CancellationToken cancellationToken,
        Func<DashboardAccount, (DashboardAccount Account, TResult Result)> change) =>
        ChangeAsync(DashboardAccount.AdminId, cancellationToken, change);

    private async Task<TResult> ChangeAsync<TResult>(
        string id, CancellationToken cancellationToken,
        Func<DashboardAccount, (DashboardAccount Account, TResult Result)> change)
    {
        await _changing.WaitAsync(cancellationToken);

        try
        {
            // One session for both, so that a reset by the command in between fails this instead of being undone
            await using var session = store.LightweightSession();
            var account = await LoadAsync(session, id, cancellationToken);
            var (changed, result) = change(account);

            session.Store(changed);
            await session.SaveChangesAsync(cancellationToken);

            return result;
        }
        finally
        {
            _changing.Release();
        }
    }

    private async Task<DashboardAccount> LoadAsync(
        IQuerySession session, string id, CancellationToken cancellationToken)
    {
        var account = await session.LoadAsync<DashboardAccount>(id, cancellationToken);
        return account ?? throw new InvalidOperationException("The account that is signed in is gone");
    }

    // Two at the same moment: the database lets one id in once
    private async Task<DashboardAccount?> InsertAsync(DashboardAccount account, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        session.Insert(account);

        try
        {
            await session.SaveChangesAsync(cancellationToken);
            return account;
        }
        catch (DocumentAlreadyExistsException)
        {
            return null;
        }
    }
}
