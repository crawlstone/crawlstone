namespace Crawlstone.Engine.Tests.Testing.Site;

// The real Chrome, as the image has it or as a cloud VM does
public static class TestChrome
{
    private static readonly string?[] Candidates =
        [Environment.GetEnvironmentVariable("CHROME_PATH"), "/opt/pw-browsers/chromium", "/opt/chrome/chrome"];

    public static string Path { get; } =
        Candidates.FirstOrDefault(File.Exists)
        ?? throw new InvalidOperationException("Set CHROME_PATH to a Chrome, docs/development.md says which");
}
