using Crawlstone.Accounts.Options;
using Microsoft.Extensions.Options;

namespace Crawlstone.Accounts.Storage;

// Before the first request, or a visitor could be faster
/// <summary>
/// Makes the local admin named in the settings, where there is none yet.
/// </summary>
public sealed partial class FirstAdmin(
    DashboardAccounts accounts, IOptions<FirstAdminOptions> options, ILogger<FirstAdmin> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var (name, password) = (options.Value.Username, options.Value.Password);
        if (password.Length == 0) return;

        // The hash of a password takes a moment, so not at every start
        var known = await accounts.FindAsync(DashboardAccount.AdminId, cancellationToken);
        if (known is not null) return;

        var admin = await accounts.CreateAdminAsync(name, password, cancellationToken);
        if (admin is not null) LogCreated();
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Made the local admin from Admin:Username and Admin:Password, which do nothing from now on")]
    private partial void LogCreated();
}
