namespace Crawlstone.Engine.Features.Searching;

public sealed class SearchOptions
{
    public const string Section = "Crawlstone:Search";

    private static readonly SearchProviderKind[] DefaultOrder =
        [SearchProviderKind.SearXng, SearchProviderKind.Brave, SearchProviderKind.Serper];

    // The first that is set up and answers serves a search. Empty for the default, which the binder would only add to
    public string[] Order
    {
        get;
        // Names of any casing read as the provider is written
        set => field = [.. value.Select(name => FindKind(name)?.Label ?? name)];
    } = [];

    // How many hits of one search are scraped at the same time
    public int ScrapeConcurrency { get; set; } = 5;

    // How long a provider is skipped after a spent quota or a refused key, in seconds
    public int CooldownSeconds { get; set; } = 300;

    public SearXngOptions SearXng { get; set; } = new();

    public BraveOptions Brave { get; set; } = new();

    public SerperOptions Serper { get; set; } = new();

    /// <summary>The providers in the order they are tried.</summary>
    public IReadOnlyList<SearchProviderKind> FindOrder() =>
        Order.Length == 0
            ? DefaultOrder
            :
            [
                .. Order
                    .Select(name => FindKind(name))
                    .OfType<SearchProviderKind>()
                    .Distinct()
            ];

    // By name alone: Enum.TryParse would take `1` and `Brave,Serper` as well
    private static SearchProviderKind? FindKind(string name)
    {
        foreach (var kind in Enum.GetValues<SearchProviderKind>())
        {
            if (kind.ToString().Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)) return kind;
        }

        return null;
    }
}
