using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>How Chrome starts: without a way out of its own (docs/plan/20-fetch-engine.md §4.3).</summary>
internal static class ChromeLaunch
{
    private static readonly TimeSpan StartLimit = TimeSpan.FromSeconds(30);

    // Nothing listens there, so a context without the gateway reaches nothing
    private const string DeadProxy = "http://127.0.0.1:9";

    // Chrome shows such a page without a request `RequestHook` could see: none is kept, nor waited for
    private const string NothingFetchedAhead =
        "PrefetchUseContentRefactor:cacheable_duration/0/prefetch_timeout_ms/1";

    // Whatever a page asks for: in a process they share `FramePause` couldn't stop a frame without the page
    private const string ProcessPerOrigin = "OriginKeyedProcessesByDefault,StrictOriginIsolation";

    // Chrome takes the argument once, and Playwright's own stands in front of this one
    private const string FeaturesOfPlaywright = "CDPScreenshotNewSurface,SkipListAccountsWithoutGaiaCookies";

    private static readonly string[] Arguments =
    [
        // Without it WebRTC sends UDP past every proxy; `--force-webrtc-ip-handling-policy` does nothing here
        "--webrtc-ip-handling-policy=disable_non_proxied_udp",

        // No name is looked up by Chrome itself, whatever feature asks for it
        "--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1",
        "--disable-quic",

        $"--enable-features={NothingFetchedAhead},{ProcessPerOrigin},{FeaturesOfPlaywright}"
    ];

    // Chrome runs what strangers wrote, and Crawlstone's environment holds its secrets
    private static readonly string[] PassedVariables =
        ["PATH", "HOME", "TMPDIR", "LANG", "TZ", "LD_LIBRARY_PATH", "FONTCONFIG_PATH", "FONTCONFIG_FILE"];

    public static BrowserTypeLaunchOptions OptionsFor(string path, bool isSandboxed)
    {
        var proxy = new Proxy
        {
            Server = DeadProxy
        };

        return new BrowserTypeLaunchOptions
        {
            ExecutablePath = path,
            Headless = true,
            ChromiumSandbox = isSandboxed,
            Args = Arguments,
            Proxy = proxy,
            Env = Environments(),
            Timeout = (float)StartLimit.TotalMilliseconds,

            // The host ends Chrome itself, after the last page
            HandleSIGINT = false,
            HandleSIGTERM = false,
            HandleSIGHUP = false
        };
    }

    private static IEnumerable<KeyValuePair<string, string>> Environments() =>
    [
        .. from name in PassedVariables
           let value = Environment.GetEnvironmentVariable(name)
           where value is not null
           select KeyValuePair.Create(name, value)
    ];
}
