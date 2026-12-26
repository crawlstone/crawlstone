using Crawlstone.Engine.Firecrawl.Requests;

namespace Crawlstone.Engine.Firecrawl.Search;

// A kind of page a search can be narrowed to, by its sites or by an operator of the engines
internal sealed record CompatCategory(string Name, IReadOnlyList<string> Sites, string? Operator = null)
{
    public static readonly CompatCategory GitHub = new("github", ["github.com"]);

    public static readonly CompatCategory Pdf = new("pdf", [], "filetype:pdf");

    public static readonly CompatCategory Research = new("research",
    [
        "arxiv.org", "ncbi.nlm.nih.gov", "semanticscholar.org", "sciencedirect.com", "springer.com",
        "nature.com", "ieee.org", "acm.org", "biorxiv.org", "researchgate.net"
    ]);

    private static readonly CompatCategory[] All = [GitHub, Pdf, Research];

    public static CompatCategory Of(NamedOption sent) =>
        All.FirstOrDefault(category => category.Name == sent.Name)
        ?? throw CompatRefusals.Of(
            sent.Path,
            $"Crawlstone does not support the category {CompatRefusals.Quote(sent.Name)}. " +
            "It has github, pdf and research.");

    public bool Holds(Uri url) =>
        Operator is null
            ? Sites.Any(site => IsOf(url.IdnHost, site))
            : url.AbsolutePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    private static bool IsOf(string host, string site) =>
        host.Equals(site, StringComparison.OrdinalIgnoreCase)
        || host.EndsWith($".{site}", StringComparison.OrdinalIgnoreCase);
}
