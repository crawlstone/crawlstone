using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Chrome;

// One running Chrome with the Playwright driver that steers it
internal sealed class ChromeProcess
{
    // Playwright takes a picture only once every font has come, however long a site holds one back
    private const string NoWaitForFonts = "PW_TEST_SCREENSHOT_NO_FONTS_READY";

    private const string ProfileArgument = "--user-data-dir=";

    // All pages wait for the one start, so a Chrome that hangs right behind it must not hold them up for good
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan CloseLimit = TimeSpan.FromSeconds(5);

    // Playwright tells of a closed page a moment before it tells of the end of Chrome
    private static readonly TimeSpan EndNotice = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan OldestAge = TimeSpan.FromMinutes(30);

    private readonly Lock _lock = new();

    private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _hung = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly IPlaywright _playwright;

    private readonly NetworkClock _clock;

    private readonly long _startedAt;

    private int _pages;

    private int _served;

    private bool _isRetired;

    private ChromeProcess(
        IPlaywright playwright, IBrowser browser, ProcessIdentity identity, string? profile, NetworkClock clock)
    {
        Browser = browser;
        Profile = profile;
        Identity = identity;
        _clock = clock;
        _playwright = playwright;
        _startedAt = clock.Now;
        browser.Disconnected += (_, _) => _ended.TrySetResult();
    }

    public IBrowser Browser { get; }

    public ProcessIdentity Identity { get; }

    // The folder Playwright made for it, which stays when Chrome is killed
    public string? Profile { get; }

    // Completes when it is retired and its last page is gone
    public Task Left => _left.Task;

    // Completes when one of its pages found that it hangs
    public Task Hung => _hung.Task;

    public static async Task<ChromeProcess> StartAsync(string path, bool isSandboxed, NetworkClock clock)
    {
        // Read by Playwright's own process, which inherits it; PageVisit waits for them with a limit
        Environment.SetEnvironmentVariable(NoWaitForFonts, "1");
        var playwright = await Playwright.CreateAsync();

        try
        {
            var browser = await playwright.Chromium.LaunchAsync(ChromeLaunch.OptionsFor(path, isSandboxed));
            var id = await ReadProcessIdAsync(browser).WaitAsync(AnswerLimit, clock.Provider);
            var profile = await ReadProfileAsync(id);

            return new ChromeProcess(playwright, browser, ProcessIdentity.Of(id), profile, clock);
        }
        catch
        {
            await DisposeAsync(playwright, clock);
            throw;
        }
    }

    // Neither Playwright nor Chrome tells it; where the system has no such file, the folder just stays
    private static async Task<string?> ReadProfileAsync(int processId)
    {
        var path = $"/proc/{processId.ToString(CultureInfo.InvariantCulture)}/cmdline";
        if (!File.Exists(path)) return null;

        var arguments = await File.ReadAllTextAsync(path);

        return arguments
            .Split('\0')
            .FirstOrDefault(argument => argument.StartsWith(ProfileArgument, StringComparison.Ordinal))
            ?[ProfileArgument.Length..];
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

    // Whether Chrome is gone, whoever ended it, asked after an error it may have caused
    public async Task<bool> HasEndedAsync()
    {
        try
        {
            await _ended.Task.WaitAsync(EndNotice, _clock.Provider);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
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

    // Counts a page in; false once it is retired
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

    public void ReportHung() => _hung.TrySetResult();

    // Takes no further page; false when it was retired before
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
        await DisposeAsync(_playwright, _clock);
    }

    // The driver itself waits half a minute for a Chrome that hangs
    private static async Task DisposeAsync(IPlaywright playwright, NetworkClock clock)
    {
        try
        {
            await Task.Run(playwright.Dispose).WaitAsync(CloseLimit, clock.Provider);
        }
        catch (TimeoutException)
        {
            // The driver ends with Crawlstone, whose end closes its input
        }
    }
}
