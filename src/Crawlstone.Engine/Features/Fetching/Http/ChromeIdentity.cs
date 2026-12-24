namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>The Chrome the image ships, whose requests the HTTP rung copies. A test reads the Dockerfile.</summary>
internal static class ChromeIdentity
{
    public const string MajorVersion = "159";

    public const string UserAgent =
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) "
        + $"Chrome/{MajorVersion}.0.0.0 Safari/537.36";

    // As Chrome on Android writes itself, whatever the phone
    private const string MobileUserAgent =
        "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) "
        + $"Chrome/{MajorVersion}.0.0.0 Mobile Safari/537.36";

    public const string Brands = $"\"Chromium\";v=\"{MajorVersion}\", \"Not/A)Brand\";v=\"8\"";

    public const string Platform = "\"Linux\"";

    public static string UserAgentOf(bool isMobile) =>
        isMobile
            ? MobileUserAgent
            : UserAgent;
}
