namespace Flint.Features.Fetching.Browsing;

/// <summary>Where the Chrome is that renders pages. Without one Flint fetches over HTTP only.</summary>
internal sealed class ChromeOptions
{
    /// <summary>The variable the image sets.</summary>
    public const string EnvironmentVariable = "CHROME_PATH";

    public const string SandboxKey = "Flint:Browser:Sandbox";

    public string? Path { get; set; }

    public ChromeSandbox Sandbox { get; set; }

    public bool IsValid => string.IsNullOrEmpty(Path) || File.Exists(Path);
}
