namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Where the Chrome is that renders pages; without one Crawlstone fetches over HTTP only
internal sealed class ChromeOptions
{
    // The variable the image sets
    public const string EnvironmentVariable = "CHROME_PATH";

    public const string SandboxKey = "Crawlstone:Browser:Sandbox";

    public string? Path { get; set; }

    public ChromeSandbox Sandbox { get; set; }
}
