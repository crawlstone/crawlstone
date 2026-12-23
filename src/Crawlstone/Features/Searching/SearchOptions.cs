using System.ComponentModel.DataAnnotations;
using Crawlstone.Components.Words;
using Crawlstone.Infrastructure.Settings;

namespace Crawlstone.Features.Searching;

[RuntimeSettings("Search", Order = 30)]
public sealed class SearchOptions : IValidatableObject
{
    [Setting(
        "Provider order",
        "SearXNG, Brave and Serper, one per line: the first that is set up and answers serves a search.")]
    public string[] Order
    {
        get;
        // Stored and configured names of any casing read as the provider is written
        set => field = [.. value.Select(name => FindKind(name)?.Label ?? name)];
    } = [SearchProviderKind.SearXng.Label, "Brave", "Serper"];

    [Setting("Scrapes per search", "How many hits of one search are scraped at the same time."), Range(1, 50)]
    public int ScrapeConcurrency { get; set; } = 5;

    [Setting("Provider rest", "How long a provider is skipped after a spent quota or a refused key.", Unit = "seconds")]
    [Range(0, 86_400)]
    public int CooldownSeconds { get; set; } = 300;

    public SearXngOptions SearXng { get; set; } = new();

    public BraveOptions Brave { get; set; } = new();

    public SerperOptions Serper { get; set; } = new();

    /// <summary>The providers in the order they are tried.</summary>
    public IReadOnlyList<SearchProviderKind> FindOrder() =>
    [
        .. Order
            .Select(name => FindKind(name))
            .OfType<SearchProviderKind>()
            .Distinct()
    ];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasUnknown = Order.Any(name => FindKind(name) is null);
        var hasTwice = FindOrder().Count != Order.Length;
        if (hasUnknown || hasTwice)
            yield return new ValidationResult("Enter SearXNG, Brave or Serper, each at most once.", [nameof(Order)]);
    }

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
