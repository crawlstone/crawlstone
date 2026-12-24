using Crawlstone.Engine.Features.Scraping.Requests;

namespace Crawlstone.Engine.Features.Mapping;

/// <summary>Which links are worth a visit at all, whatever the crawl covers.</summary>
internal static class LinkRules
{
    private const int LongestUrl = 2_048;

    // A path like /a/b/a/b/a/b comes from a relative link that a site resolves against itself, without end
    private const int MostRepeats = 4;

    // Nothing a page can be read from; documents are not among them
    private static readonly HashSet<string> Files = new(
        [
            "7z", "aac", "apk", "avi", "avif", "bin", "bmp", "bz2", "css", "deb", "dmg", "eot", "eps", "exe", "flac",
            "flv", "gif", "gz", "heic", "ico", "iso", "jar", "jpeg", "jpg", "js", "m4a", "m4v", "map", "mjs", "mkv",
            "mov", "mp3", "mp4", "mpeg", "mpg", "msi", "ogg", "ogv", "otf", "pkg", "png", "psd", "rar", "rpm", "svg",
            "swf", "tar", "tgz", "tif", "tiff", "ttf", "wasm", "wav", "webm", "webmanifest", "webp", "wma", "wmv",
            "woff", "woff2", "xz", "zip"
        ],
        StringComparer.OrdinalIgnoreCase);

    public static bool IsPage(Uri url) =>
        TargetUrl.IsWeb(url)
        && url.UserInfo.Length == 0
        && url.AbsoluteUri.Length <= LongestUrl
        && !IsFile(url)
        && !IsLoop(url);

    private static bool IsFile(Uri url)
    {
        var extension = Path.GetExtension(url.AbsolutePath.AsSpan());

        return extension.Length > 1 && Files.GetAlternateLookup<ReadOnlySpan<char>>().Contains(extension[1..]);
    }

    private static bool IsLoop(Uri url) =>
        url.AbsolutePath
            .Split('/')
            .CountBy(segment => segment)
            .Any(segment => segment.Value > MostRepeats);
}
