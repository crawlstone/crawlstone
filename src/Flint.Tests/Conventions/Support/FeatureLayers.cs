using System.Text.RegularExpressions;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions.Support;

// Which feature may name which (docs/plan/00-cto-plan.md §3), each violation as "<file>:<line>: <what to do>"
public static partial class FeatureLayers
{
    private const string Features = "src/Flint/Features/";

    private const string Infrastructure = "src/Flint/Infrastructure/";

    // From the bottom up: a feature names those of the lines below its own
    private static readonly string[][] Layers =
    [
        ["Settings", "Status"],
        ["Audit"],
        ["ApiKeys", "Proxies"],
        ["Fetching"],
        ["Content", "Extraction"],
        ["Activity"],
        ["Scraping"],
        ["Mapping", "Searching"],
        ["Jobs"],
        ["Compat", "Playground"]
    ];

    // Every hand-written .cs and .razor file of the app
    public static IReadOnlyList<string> Files { get; } =
    [
        .. SourceFiles.Production,
        .. TestSources.FilesUnder(Path.Combine(TestSources.RepositoryDirectory, "src/Flint"), "*.razor")
            .Select(TestSources.RelativePath)
    ];

    public static IReadOnlyList<string> Folders { get; } =
    [
        .. Directory.EnumerateDirectories(Path.Combine(TestSources.RepositoryDirectory, Features))
            .Select(folder => Path.GetFileName(folder)!)
            .Order()
    ];

    public static IReadOnlyList<string> Known { get; } = [.. Layers.SelectMany(layer => layer).Order()];

    public static IEnumerable<string> Violations(string file, IReadOnlyList<string> lines) =>
        lines
            .Select((line, index) => (Number: index + 1, Code: SourceRules.CodeOf(line)))
            .SelectMany(line => FeatureName()
                .Matches(line.Code)
                .Select(match => match.Groups["name"].Value)
                .Where(name => !MayName(file, name))
                .Select(name => $"{file}:{line.Number}: {HintFor(file, name)}"));

    private static bool MayName(string file, string named)
    {
        if (file.StartsWith(Infrastructure)) return false;
        if (OwnerOf(file) is not { } owner || owner == named) return true;

        return LayerOf(named) < LayerOf(owner);
    }

    private static string HintFor(string file, string named) =>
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

    [GeneratedRegex(@"\bFlint\.Features\.(?<name>\w+)")]
    private static partial Regex FeatureName();
}
