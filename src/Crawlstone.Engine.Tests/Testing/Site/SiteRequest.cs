namespace Crawlstone.Engine.Tests.Testing.Site;

// What a host was asked, Path with its query; At is a timestamp of the real clock, for how far apart two requests came
public sealed record SiteRequest(
    string Host,
    string Method,
    string Path,
    string Protocol,
    IReadOnlyList<KeyValuePair<string, string>> Headers,
    long At)
{
    // As it was sent, or null
    public string? Header(string name) =>
        Headers
            .Where(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(header => header.Value)
            .FirstOrDefault();
}
