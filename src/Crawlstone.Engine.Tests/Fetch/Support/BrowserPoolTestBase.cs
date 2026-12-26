using System.Diagnostics;
using System.Text.Json;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// A pool of its own with the real Chrome, so a test can end it
[Collection(nameof(BrowserTestCollection))]
public abstract class BrowserPoolTestBase : GatewayTestBase
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("crawlstone-pool-");

    internal BrowserPool Pool { get; private set; } = null!;

    internal ChromeRecords Records { get; private set; } = null!;

    protected FixedOptions<BrowserSettings> Browser { get; } = new(new BrowserSettings());

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Records = new ChromeRecords(_folder.FullName, NullLogger<ChromeRecords>.Instance);
        Pool = PoolWith(TestChrome.Path);
    }

    internal BrowserPool PoolWith(string path) => PoolWith(path, Records, NullLogger<BrowserPool>.Instance);

    internal BrowserPool PoolWith(string path, ChromeRecords records, ILogger<BrowserPool> logger)
    {
        var chrome = new FixedOptions<ChromeOptions>(new ChromeOptions
        {
            Path = path
        });

        var starter = new ChromeStarter(chrome, Clock, NullLogger<ChromeStarter>.Instance);

        return new BrowserPool(Gateway, starter, records, Clock, chrome, Browser, logger);
    }

    internal Task<BrowserLease> LeaseAsync(CancellationToken? cancellationToken = null) =>
        Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), cancellationToken ?? Ct);

    internal static async Task<IResponse?> OpenAsync(BrowserLease lease, Uri url)
    {
        var page = await lease.Context.NewPageAsync();

        return await page.GotoAsync(url.AbsoluteUri).WaitAsync(Ct);
    }

    protected string FolderOf(string name) => _folder.CreateSubdirectory(name).FullName;

    // Ends as a crash does, without a word to anyone
    internal static void Crash(BrowserLease lease) => lease.Chrome.Identity.Kill();

    internal static Task EndOf(BrowserLease lease) => ProcessTree.WaitForEndAsync(lease.Chrome.Identity.Id, Ct);

    internal Task WriteRecordAsync(ChromeRecord record) =>
        File.WriteAllTextAsync(
            Path.Combine(_folder.FullName, $"{record.Chrome.Id}.json"), JsonSerializer.Serialize(record), Ct);

    // Takes no more orders, like a Chrome that hangs
    internal static async Task FreezeAsync(BrowserLease lease)
    {
        using var kill = Process.Start("kill", ["-STOP", $"{lease.Chrome.Identity.Id}"]);
        await kill.WaitForExitAsync(Ct);
    }

    public override async ValueTask DisposeAsync()
    {
        await Pool.StopAsync(CancellationToken.None);
        Pool.Dispose();
        _folder.Delete(recursive: true);
        await base.DisposeAsync();
    }
}
