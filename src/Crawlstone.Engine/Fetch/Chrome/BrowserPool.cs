using System.Collections.Concurrent;
using Crawlstone.Engine.Fetch.Gateway;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Chrome;

// One Chrome for all requests, replaced after many pages, a while, a crash or a page it could not close
internal sealed partial class BrowserPool : IHostedService, IDisposable
{
    private const string Hung = "hung";

    private static readonly TimeSpan OpenLimit = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan CloseLimit = TimeSpan.FromSeconds(5);

    // How long a retired Chrome waits for its last pages: more than the 5 minutes a request can take
    private static readonly TimeSpan DrainLimit = TimeSpan.FromMinutes(6);

    // The same for one that hangs, whose pages may still load in the next one
    private static readonly TimeSpan HangLimit = TimeSpan.FromSeconds(60);

    private readonly Lock _lock = new();

    private readonly CancellationTokenSource _stopping = new();

    // Pages being closed and Chromes being ended, which a shutdown waits for
    private readonly ConcurrentDictionary<Task, byte> _endings = new();

    private readonly PagePlaces _places;

    private readonly EgressGateway _gateway;

    private readonly ChromeStarter _starter;

    private readonly ChromeRecords _records;

    private readonly NetworkClock _clock;

    private readonly ILogger<BrowserPool> _logger;

    private readonly IOptions<ChromeOptions> _chrome;

    private readonly IOptionsMonitor<BrowserSettings> _settings;

    private readonly IDisposable? _changes;

    private Task<ChromeProcess>? _current;

    public BrowserPool(
        EgressGateway gateway, ChromeStarter starter, ChromeRecords records, NetworkClock clock,
        IOptions<ChromeOptions> chrome, IOptionsMonitor<BrowserSettings> settings, ILogger<BrowserPool> logger)
    {
        _clock = clock;
        _logger = logger;
        _chrome = chrome;
        _gateway = gateway;
        _starter = starter;
        _records = records;
        _settings = settings;
        _places = new PagePlaces(() => settings.CurrentValue.MaxPages);
        _changes = settings.OnChange(_ => _places.Refresh());
    }

    public bool IsAvailable => _settings.CurrentValue.Enabled && !string.IsNullOrEmpty(_chrome.Value.Path);

    public PagePlaces Places => _places;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var killed = _records.KillLeftBehind();
        if (killed > 0) LogLeftBehind(killed);

        return Task.CompletedTask;
    }

    // Throws BrowserLostException when Chrome ends meanwhile, CrawlstoneException when no context can be had
    public async Task<BrowserLease> LeaseAsync(
        Egress egress, BrowserNewContextOptions options, CancellationToken cancellationToken,
        ProxyTraffic? traffic = null, Guid owner = default)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token);

        try
        {
            await _places.EnterAsync(either.Token, owner);
            return await OpenAsync(egress, options, traffic, owner, either.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw Unavailable("Crawlstone is shutting down", exception);
        }
    }

    // Holds a place, which the lease takes over
    private async Task<BrowserLease> OpenAsync(
        Egress egress, BrowserNewContextOptions options, ProxyTraffic? traffic, Guid owner,
        CancellationToken cancellationToken)
    {
        ChromeProcess? chrome = null;
        GatewaySession? session = null;

        try
        {
            chrome = await EnterChromeAsync(cancellationToken);
            session = _gateway.Open(egress, traffic);
            var context = await CreateContextAsync(chrome, session, options, cancellationToken);
            FetchTelemetry.CountPage(1);

            return new BrowserLease(context, session, chrome, lease => Track(ReleaseAsync(lease, owner)));
        }
        catch
        {
            session?.Dispose();
            chrome?.Leave();
            _places.Leave(owner);
            throw;
        }
    }

    private async Task<ChromeProcess> EnterChromeAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            // A start that is over is not waited for, so the wait below would never see the end of the caller
            cancellationToken.ThrowIfCancellationRequested();
            var chrome = await GetCurrentAsync().WaitAsync(cancellationToken);
            if (chrome.TryEnter()) return chrome;
        }
    }

    // One start for all who wait, which goes on when the first of them gives up
    private Task<ChromeProcess> GetCurrentAsync()
    {
        lock (_lock)
        {
            if (_current is { IsCompletedSuccessfully: true, Result: var chrome }
                && chrome.IsSpent(_settings.CurrentValue.RecycleAfterPages))
            {
                Retire(chrome, chrome.Browser.IsConnected ? "spent" : "lost");

                // One that ended while it started was retired before it was the current one
                _current = null;
            }

            if (_current is null or { IsFaulted: true }) _current = StartChromeAsync();
            return _current;
        }
    }

    private async Task<ChromeProcess> StartChromeAsync()
    {
        // Not under the caller's lock
        await Task.Yield();

        try
        {
            var chrome = await _starter.StartAsync();
            chrome.Browser.Disconnected += (_, _) => Retire(chrome, "lost");
            _records.Add(chrome.Identity, chrome.Profile);

            return chrome;
        }
        catch (Exception exception)
        {
            LogNotStarted(exception);
            throw Unavailable("The browser did not start", exception);
        }
    }

    private async Task<IBrowserContext> CreateContextAsync(
        ChromeProcess chrome, GatewaySession session, BrowserNewContextOptions options,
        CancellationToken cancellationToken)
    {
        options.Proxy = new Proxy
        {
            Server = _gateway.Address,
            Username = GatewaySession.User,
            Password = session.Password
        };

        var creating = chrome.Browser.NewContextAsync(options);

        try
        {
            return await creating.WaitAsync(OpenLimit, _clock.Provider, cancellationToken);
        }
        catch (PlaywrightException exception)
        {
            if (!await chrome.HasEndedAsync()) throw Unavailable("The browser opened no page", exception);

            Retire(chrome, "lost");
            throw new BrowserLostException(exception);
        }
        catch (TimeoutException exception)
        {
            Track(CloseLateAsync(creating));
            Retire(chrome, Hung);
            throw new BrowserLostException(exception);
        }
        catch (OperationCanceledException)
        {
            Track(CloseLateAsync(creating));
            throw;
        }
    }

    // Nobody waits for it any more, but it would stay open in Chrome
    private async Task CloseLateAsync(Task<IBrowserContext> creating)
    {
        try
        {
            var context = await creating.WaitAsync(OpenLimit, _clock.Provider);
            await context.CloseAsync().WaitAsync(CloseLimit, _clock.Provider);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            // It ends with its Chrome
        }
    }

    private async Task ReleaseAsync(BrowserLease lease, Guid owner)
    {
        lease.Session.Dispose();

        try
        {
            await lease.Context.CloseAsync().WaitAsync(CloseLimit, _clock.Provider);
        }
        catch (TimeoutException)
        {
            Retire(lease.Chrome, Hung);
        }
        catch (PlaywrightException)
        {
            // Its Chrome is gone, and it with it
        }

        lease.Chrome.Leave();
        _places.Leave(owner);
        FetchTelemetry.CountPage(-1);
    }

    private void Retire(ChromeProcess chrome, string reason)
    {
        // Also one that was replaced before, whose pages would wait for it as long as a page may take
        if (reason is Hung) chrome.ReportHung();

        lock (_lock)
        {
            if (!chrome.Retire()) return;
            if (_current is { IsCompletedSuccessfully: true } && _current.Result == chrome) _current = null;
        }

        LogRetired(chrome.Identity.Id, reason);
        FetchTelemetry.CountRestart(reason);
        Track(Task.Run(() => EndAsync(chrome)));
    }

    private async Task EndAsync(ChromeProcess chrome)
    {
        try
        {
            if (chrome.Browser.IsConnected) await DrainAsync(chrome);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            // Its last pages end with it
        }

        await chrome.CloseAsync();
        _records.Remove(chrome.Identity, chrome.Profile);
    }

    private async Task DrainAsync(ChromeProcess chrome)
    {
        await Task.WhenAny(chrome.Left, chrome.Hung).WaitAsync(DrainLimit, _clock.Provider, _stopping.Token);
        await chrome.Left.WaitAsync(HangLimit, _clock.Provider, _stopping.Token);
    }

    private void Track(Task ending)
    {
        _endings[ending] = 0;
        _ = ending.ContinueWith(
            done => _endings.TryRemove(done, out _), CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        await RetireLastAsync();

        // Each has limits of its own; one ending can start another
        while (!_endings.IsEmpty)
        {
            await Task.WhenAll(_endings.Keys);
        }
    }

    private async Task RetireLastAsync()
    {
        try
        {
            if (_current is { } current) Retire(await current, "stopped");
        }
        catch (CrawlstoneException)
        {
            // It never started
        }
    }

    private static CrawlstoneException Unavailable(string message, Exception cause) =>
        new(new CrawlstoneError(ErrorCode.Internal, message), cause);

    public void Dispose() => _changes?.Dispose();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ended {Count} Chrome processes an earlier run left behind")]
    private partial void LogLeftBehind(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Chrome did not start")]
    private partial void LogNotStarted(Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Chrome {ProcessId} takes no further page: {Reason}")]
    private partial void LogRetired(int processId, string reason);
}
