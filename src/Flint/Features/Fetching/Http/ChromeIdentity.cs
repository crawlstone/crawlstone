namespace Flint.Features.Fetching.Http;

/// <summary>The Chrome the image ships, whose requests the HTTP rung copies. A test reads the Dockerfile.</summary>
internal static class ChromeIdentity
{
    public const string MajorVersion = "158";

    public const string UserAgent =
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) "
        + $"Chrome/{MajorVersion}.0.0.0 Safari/537.36";

    public const string Brands = $"\"Chromium\";v=\"{MajorVersion}\", \"Not_A Brand\";v=\"24\"";

    public const string Platform = "\"Linux\"";
}
