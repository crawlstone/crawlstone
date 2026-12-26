using Crawlstone.Security.Accounts;
using JasperFx.CommandLine;

namespace Crawlstone.Security.Commands;

/// <summary>
/// The way back in for whoever has the server: <c>dotnet Crawlstone.dll reset-admin</c>.
/// </summary>
[Description("Gives the local admin a new password and turns their second factor off", Name = "reset-admin")]
public sealed class ResetAdminCommand : JasperFxAsyncCommand<NetCoreInput>
{
    public override async Task<bool> Execute(NetCoreInput input)
    {
        using var host = input.BuildHost();
        var accounts = host.Services.GetRequiredService<DashboardAccounts>();
        var (name, password) = await accounts.ResetAsync(CancellationToken.None);

        Console.WriteLine($"Username: {name}");
        Console.WriteLine($"Password: {password}");
        Console.WriteLine("Two-factor sign-in is off for this account, and its sessions have ended.");

        return true;
    }
}
