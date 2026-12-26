using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Under Auto, a sandbox refused before any start had one is off for all later starts; log and health check say so
internal sealed partial class ChromeStarter(
    IOptions<ChromeOptions> chrome, NetworkClock clock, ILogger<ChromeStarter> logger)
{
    // What Playwright makes of the words Chrome ends with, whatever the reason
    private const string Refusal = "Chromium sandboxing failed!";

    private volatile bool _isRefused;

    private volatile bool _isAllowed;

    // Whether Chrome should have a sandbox and has none
    public bool IsRefused => _isRefused;

    public async Task<ChromeProcess> StartAsync()
    {
        var (path, sandbox) = (chrome.Value.Path!, chrome.Value.Sandbox);
        if (sandbox == ChromeSandbox.Off || _isRefused) return await ChromeProcess.StartAsync(path, false, clock);

        try
        {
            var process = await ChromeProcess.StartAsync(path, true, clock);
            _isAllowed = true;

            return process;
        }
        catch (PlaywrightException exception) when (IsRefusedForGood(sandbox, exception))
        {
            LogRefused();
            _isRefused = true;
        }

        return await ChromeProcess.StartAsync(path, false, clock);
    }

    // One bad moment, such as no namespace left, must not cost the sandbox for good, nor may any other failure
    private bool IsRefusedForGood(ChromeSandbox sandbox, PlaywrightException exception) =>
        sandbox == ChromeSandbox.Auto
        && !_isAllowed
        && exception.Message.Contains(Refusal, StringComparison.Ordinal);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The system refuses Chrome its sandbox, so pages run in Chrome without one: see docs/operations.md")]
    private partial void LogRefused();
}
