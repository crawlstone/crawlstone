using System.Text.Json;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>One running Chrome with the Playwright driver that steers it.</summary>
internal sealed class ChromeProcess
{
    private static readonly TimeSpan CloseLimit = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan OldestAge = TimeSpan.FromMinutes(30);

    private readonly Lock _lock = new();

    private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly IPlaywright _playwright;

    private readonly NetworkClock _clock;

    private readonly long _startedAt;

    private int _pages;

    private int _served;

    private bool _isRetired;

    private ChromeProcess(IPlaywright playwright, IBrowser browser, ProcessIdentity identity, NetworkClock clock)
    {
        Browser = browser;
        Identity = identity;
        _clock = clock;
        _playwright = playwright;
        _startedAt = clock.Now;
        browser.Disconnected += (_, _) => _ended.TrySetResult();
    }

    public IBrowser Browser { get; }

    public ProcessIdentity Identity { get; }

    /// <summary>Completes when it is retired and its last page is gone.</summary>
    public Task Left => _left.Task;

    /// <summary>Completes when Chrome is gone, whoever ended it.</summary>
    public Task Ended => _ended.Task;

    public static async Task<ChromeProcess> StartAsync(string path, NetworkClock clock)
    {
        var playwright = await Playwright.CreateAsync();

        try
        {
            var browser = await playwright.Chromium.LaunchAsync(ChromeLaunch.OptionsFor(path));
            var id = await ReadProcessIdAsync(browser);

            return new ChromeProcess(playwright, browser, ProcessIdentity.Of(id), clock);
        }
        catch
        {
            playwright.Dispose();
            throw;
        }
    }

    private static async Task<int> ReadProcessIdAsync(IBrowser browser)
    {
        var session = await browser.NewBrowserCDPSessionAsync();
        var answer = await session.SendAsync("SystemInfo.getProcessInfo");
        await session.DetachAsync();

        return answer!.Value
            .GetProperty("processInfo")
            .EnumerateArray()
            .Single(IsBrowser)
            .GetProperty("id")
            .GetInt32();

        static bool IsBrowser(JsonElement process) => process.GetProperty("type").GetString() == "browser";
    }

    public bool IsSpent(int mostPages)
    {
        lock (_lock)
        {
            return _isRetired
                || _served >= mostPages
                || !Browser.IsConnected
                || _clock.Since(_startedAt) >= OldestAge;
        }
    }

    /// <summary>Counts a page in; false once it is retired.</summary>
    public bool TryEnter()
    {
        lock (_lock)
        {
            if (_isRetired) return false;

            _pages++;
            _served++;
            return true;
        }
    }

    public void Leave()
    {
        lock (_lock)
        {
            _pages--;
            if (_isRetired && _pages == 0) _left.TrySetResult();
        }
    }

    /// <summary>Takes no further page; false when it was retired before.</summary>
    public bool Retire()
    {
        lock (_lock)
        {
            if (_isRetired) return false;

            _isRetired = true;
            if (_pages == 0) _left.TrySetResult();
            return true;
        }
    }

    public async Task CloseAsync()
    {
        try
        {
            await Browser.CloseAsync().WaitAsync(CloseLimit, _clock.Provider);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            // It is gone already, or killed next
        }

        Identity.Kill();
        await DisposeDriverAsync();
    }

    private async Task DisposeDriverAsync()
    {
        try
        {
            await Task.Run(_playwright.Dispose).WaitAsync(CloseLimit, _clock.Provider);
        }
        catch (TimeoutException)
        {
            // The driver ends with Flint, whose end closes its input
        }
    }
}
