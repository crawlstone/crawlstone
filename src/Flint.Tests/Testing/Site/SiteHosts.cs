namespace Flint.Tests.Testing.Site;

// The names the site answers for; a test that scripts answers takes a numbered one of its own (TestSite.NewHost)
public static class SiteHosts
{
    public const string Shop = "shop.test";

    public const string Docs = "docs.test";

    public const string Other = "other.test";

    public const string SubDocs = "sub.docs.test";

    private const int NumberedHosts = 500;

    public static IReadOnlyList<string> All { get; } =
    [
        Shop,
        Docs,
        Other,
        SubDocs,
        .. Enumerable.Range(1, NumberedHosts).Select(Numbered)
    ];

    public static string Numbered(int number) =>
        number <= NumberedHosts
            ? $"t{number}.test"
            : throw new InvalidOperationException($"Raise {nameof(NumberedHosts)}, a fixture used them all");
}
