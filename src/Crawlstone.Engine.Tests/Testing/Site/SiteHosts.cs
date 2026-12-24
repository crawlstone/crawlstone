namespace Crawlstone.Engine.Tests.Testing.Site;

// The names the site answers for; a test that scripts answers takes a numbered one of its own (TestSite.NewHost)
public static class SiteHosts
{
    public const string Shop = "shop.test";

    public const string Docs = "docs.test";

    public const string Other = "other.test";

    public const string SubDocs = "sub.docs.test";

    // Two of one domain that Chrome trusts without a certificate, which some of its features ask for
    public const string TrustedShop = "shop.site.localhost";

    public const string TrustedLogin = "login.site.localhost";

    // One site to Crawlstone, with and without the prefix
    public const string Bare = "one.site.localhost";

    public const string WithWww = $"www.{Bare}";

    private const int NumberedHosts = 500;

    public static IReadOnlyList<string> All { get; } =
    [
        Shop,
        Docs,
        Other,
        SubDocs,
        TrustedShop,
        TrustedLogin,
        Bare,
        WithWww,
        .. Enumerable.Range(1, NumberedHosts).Select(Numbered)
    ];

    public static string Numbered(int number) =>
        number <= NumberedHosts
            ? $"t{number}.test"
            : throw new InvalidOperationException($"Raise {nameof(NumberedHosts)}, a fixture used them all");
}
