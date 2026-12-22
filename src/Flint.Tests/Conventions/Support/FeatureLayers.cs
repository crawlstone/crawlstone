using System.Text.RegularExpressions;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions.Support;

// Which feature may name which (docs/plan/00-cto-plan.md §3), each violation as "<file>:<line>: <what to do>"
public static partial class FeatureLayers
{
    private const string Features = "src/Flint/Features/";

    private const string Infrastructure = "src/Flint/Infrastructure/";

    // Its imports reach the pages of every feature
    private const string SharedImports = $"{Features}_Imports.razor";

    // From the bottom up: a feature names those of the lines below its own
    private static readonly string[][] Layers =
    [
        ["Settings", "Status"],
        ["Audit"],
        ["ApiKeys", "Proxies"],
        ["Fetching"],
        ["Content"],
        ["Extraction"],
        ["Activity"],
        ["Scraping"],
        ["Mapping", "Searching"],
        ["Jobs"],
        ["Compat", "Playground"]
    ];

    // What moves out of Jobs with S18 (D86 in ledger/decisions.md); the list only gets shorter
    public static IReadOnlyList<string> Owed { get; } =
    [
        "src/Flint/Features/Mapping/Discovery/CachedAddresses.cs",
        "src/Flint/Features/Mapping/Discovery/MapAddress.cs",
        "src/Flint/Features/Mapping/Discovery/MapScope.cs",
        "src/Flint/Features/Mapping/Discovery/SiteSitemaps.cs"
    ];

    public static IReadOnlyList<string> Folders { get; } =
    [
        .. Directory.EnumerateDirectories(Path.Combine(TestSources.RepositoryDirectory, Features))
            .Select(folder => Path.GetFileName(folder)!)
            .Order()
    ];

    public static IReadOnlyList<string> Known { get; } = [.. Layers.SelectMany(layer => layer).Order()];

    public static IEnumerable<string> Violations(string file, IReadOnlyList<string> lines) =>
        SourceRules.Code(file, lines)
            .SelectMany(line => NamesIn(file, line.Code)
                .Where(name => !MayName(file, name))
                .Select(name => $"{file}:{line.Number}: {HintFor(file, name)}"));

    // In full, from Features on, or by the feature alone, which a sibling namespace may write
    private static IEnumerable<string> NamesIn(string file, string code) =>
        FeatureName()
            .Matches(code)
            .Concat(ShortName().Matches(code).Where(_ => file.StartsWith(Features)))
            .Select(match => match.Groups["name"].Value)
            .Where(Known.Contains)
            .Distinct();

    private static bool MayName(string file, string named)
    {
        if (file.StartsWith(Infrastructure) || file == SharedImports) return false;
        if (OwnerOf(file) is not { } owner || owner == named) return true;

        return LayerOf(named) < LayerOf(owner);
    }

    private static string HintFor(string file, string named) =>
        file == SharedImports
            ? $"import {named} in the _Imports.razor of the feature that needs it"
            : HintForCode(file, named);

    private static string HintForCode(string file, string named) =>
        file.StartsWith(Infrastructure)
            ? $"Infrastructure names no feature: give {named} an interface here to implement"
            : $"{OwnerOf(file)} may not name {named}: put a contract into {OwnerOf(file)} that {named} fulfils";

    // Null for what composes the features: their registration, the shell and the program
    private static string? OwnerOf(string file)
    {
        if (!file.StartsWith(Features)) return null;

        var parts = file[Features.Length..].Split('/');

        return parts.Length > 1
            ? parts[0]
            : null;
    }

    private static int LayerOf(string feature) => Array.FindIndex(Layers, layer => layer.Contains(feature));

    [GeneratedRegex(@"\bFeatures\.(?<name>\w+)")]
    private static partial Regex FeatureName();

    // Not the span under way, whose type has the name of a feature
    [GeneratedRegex(@"(?<![\w.])(?!Activity\.Current\b)(?<name>[A-Z]\w+)\.[A-Z]")]
    private static partial Regex ShortName();
}
