using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// Which feature may name which, each violation as "<file>:<line>: <what to do>"
public static partial class FeatureLayers
{
    // Its imports reach the pages of every feature
    private const string SharedImports = "src/Crawlstone/Features/_Imports.razor";

    private static readonly string[] Features = ["src/Crawlstone.Engine/Features/", "src/Crawlstone/Features/"];

    private static readonly string[] Infrastructure =
    [
        "src/Crawlstone.Engine/Infrastructure/",
        "src/Crawlstone/Security/",
        "src/Crawlstone/Common/Dashboard/"
    ];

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

    public static IReadOnlyList<string> Folders { get; } =
    [
        .. Features
            .SelectMany(root => Directory.EnumerateDirectories(Path.Combine(TestSources.RepositoryDirectory, root)))
            .Select(folder => Path.GetFileName(folder)!)
            .Distinct()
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
            .Concat(ShortName().Matches(code).Where(_ => RootOf(file, Features) is not null))
            .Select(match => match.Groups["name"].Value)
            .Where(Known.Contains)
            .Distinct();

    private static bool MayName(string file, string named)
    {
        if (RootOf(file, Infrastructure) is not null || file == SharedImports) return false;
        if (OwnerOf(file) is not { } owner || owner == named) return true;

        return LayerOf(named) < LayerOf(owner);
    }

    private static string HintFor(string file, string named) =>
        file == SharedImports
            ? $"import {named} in the _Imports.razor of the feature that needs it"
            : HintForCode(file, named);

    private static string HintForCode(string file, string named) =>
        RootOf(file, Infrastructure) is not null
            ? $"shared code names no feature: give {named} an interface here to implement"
            : $"{OwnerOf(file)} may not name {named}: put a contract into {OwnerOf(file)} that {named} fulfils";

    // Null for what composes the features: their registration, the shell and the program
    private static string? OwnerOf(string file)
    {
        if (RootOf(file, Features) is not { } root) return null;

        var parts = file[root.Length..].Split('/');

        return parts.Length > 1
            ? parts[0]
            : null;
    }

    private static string? RootOf(string file, string[] roots) => roots.FirstOrDefault(file.StartsWith);

    private static int LayerOf(string feature) => Array.FindIndex(Layers, layer => layer.Contains(feature));

    [GeneratedRegex(@"\bFeatures\.(?<name>\w+)")]
    private static partial Regex FeatureName();

    // Not the span under way, whose type has the name of a feature
    [GeneratedRegex(@"(?<![\w.])(?!Activity\.Current\b)(?<name>[A-Z]\w+)\.[A-Z]")]
    private static partial Regex ShortName();
}
