using Crawlstone.Security.SignIn;

namespace Crawlstone.Security.Accounts;

public sealed class SessionAccounts(DashboardAccounts accounts) : ISessionAccounts
{
    public async Task<string?> FindStampAsync(string id, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(id, cancellationToken);
        return account?.Stamp;
    }

    public async Task<string> FindOrCreateStampAsync(string id, string name, CancellationToken cancellationToken)
    {
        var account = await accounts.FindOrCreateAsync(id, name, cancellationToken);
        return account.Stamp;
    }
}
