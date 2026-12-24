namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>The addresses sites send a visitor to who hasn't agreed to their cookies yet.</summary>
internal static class ConsentAddress
{
    // As the first label of a host, or as a whole segment of a path
    private static readonly HashSet<string> Marks =
        new(
            [
                "consent", "cookie-consent", "cookieconsent", "cookiewall", "cookie-wall", "gdpr-consent", "zustimmung",
                "privacy-consent", "myprivacy"
            ],
            StringComparer.OrdinalIgnoreCase);

    public static bool IsMarked(Uri url) =>
        IsOwnHost(url) || url.AbsolutePath.Split('/').Any(Marks.Contains);

    /// <summary>Whether the address names the page to go on to, or is a host for nothing but consent.</summary>
    public static bool LeadsBackTo(Uri asked, Uri url) =>
        IsOwnHost(url)
        || Uri.UnescapeDataString(url.Query).Contains(asked.IdnHost, StringComparison.OrdinalIgnoreCase);

    private static bool IsOwnHost(Uri url) => Marks.Contains(url.IdnHost.Split('.')[0]);
}
