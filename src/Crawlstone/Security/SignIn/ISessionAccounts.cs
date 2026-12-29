namespace Crawlstone.Security.SignIn;

/// <summary>
/// What a session has to know about its account: the stamp, which changes when the account's sessions end.
/// </summary>
public interface ISessionAccounts
{
    /// <summary>
    /// The account id of the local admin.
    /// </summary>
    const string LocalAdminId = "admin";

    /// <summary>
    /// The account's stamp, or <c>null</c> when there is no such account.
    /// </summary>
    Task<string?> FindStampAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// The stamp of a person of the provider, whose account is made at their first sign-in.
    /// </summary>
    Task<string> FindOrCreateStampAsync(string id, string name, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the account a new stamp, which ends its sessions in every browser.
    /// </summary>
    Task EndSessionsAsync(string id, CancellationToken cancellationToken);
}
