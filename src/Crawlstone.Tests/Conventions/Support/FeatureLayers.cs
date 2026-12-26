using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// Which feature may name which, each violation as "<file>:<line>: <what to do>"
public static partial class FeatureLayers
{
    // Its imports reach the pages of every feature
    private const string SharedImports = "src/Crawlstone/Components/_Imports.razor";

    private const string EngineFeatures = "src/Crawlstone.Engine/Features/";

    private const string Host = "src/Crawlstone/";

    private const string HostComponents = $"{Host}Components/";

    // The host's folders that are no feature; every other one must have a layer
    private static readonly string[] NoFeature =
    [
        "Common", "Components", "Properties", "Security", "bin", "obj", "wwwroot",
        "Gallery", "Layout", "Pages", "Shared"
    ];

    private static readonly string[] Infrastructure =
    [
        "src/Crawlstone.Engine/Infrastructure/",
        "src/Crawlstone.Engine/Telemetry/",
        "src/Crawlstone.Engine/Critterstack/",
        "src/Crawlstone.Engine/Security/",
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
        .. FoldersIn(EngineFeatures)
            .Concat(FoldersIn(Host).Concat(FoldersIn(HostComponents)).Except(NoFeature))
            .Distinct()
            .Order()
    ];

    public static IReadOnlyList<string> Known { get; } = [.. Layers.SelectMany(layer => layer).Order()];

    public static IEnumerable<string> Violations(string file, IReadOnlyList<string> lines) =>
        SourceRules.Code(file, lines)
            .SelectMany(line => NamesIn(file, line.Code)
                .Where(name => !MayName(file, name))
                .Select(name => $"{file}:{line.Number}: {HintFor(file, name)}"));

    private static IEnumerable<string> FoldersIn(string root) =>
        Directory
            .EnumerateDirectories(Path.Combine(TestSources.RepositoryDirectory, root))
            .Select(folder => Path.GetFileName(folder)!);

    // In full, from Features or the host's folder on, or by the feature alone, which a sibling namespace may write
    private static IEnumerable<string> NamesIn(string file, string code) =>
        FeatureName()
            .Matches(code)
            .Concat(HostName().Matches(code))
            .Concat(ShortName().Matches(code).Where(_ => MayShorten(file)))
            .Select(match => match.Groups["name"].Value)
            .Where(Known.Contains)
            .Distinct();

    // The Engine's Infrastructure has no feature beside it, so there a short name is another type
    private static bool MayShorten(string file) =>
        OwnerOf(file) is not null || (IsInfrastructure(file) && file.StartsWith(Host));

    private static bool MayName(string file, string named)
    {
        if (IsInfrastructure(file) || file == SharedImports) return false;
        if (OwnerOf(file) is not { } owner || owner == named) return true;

        return LayerOf(named) < LayerOf(owner);
    }

    private static string HintFor(string file, string named) =>
        file == SharedImports
            ? $"import {named} in the _Imports.razor of the feature that needs it"
            : HintForCode(file, named);

    private static string HintForCode(string file, string named) =>
        IsInfrastructure(file)
            ? $"shared code names no feature: give {named} an interface here to implement"
            : $"{OwnerOf(file)} may not name {named}: put a contract into {OwnerOf(file)} that {named} fulfils";

    // Null for what composes the features: their registration, the shell and the program
    private static string? OwnerOf(string file) => EngineOwnerOf(file) ?? HostOwnerOf(file);

    private static string? EngineOwnerOf(string file)
    {
        if (!file.StartsWith(EngineFeatures)) return null;

        var parts = file[EngineFeatures.Length..].Split('/');

        return parts.Length > 1
            ? parts[0]
            : null;
    }

    // Components/<Feature>/ and <Feature>/ of the host
    private static string? HostOwnerOf(string file)
    {
        var root = file.StartsWith(HostComponents)
            ? HostComponents
            : Host;

        if (!file.StartsWith(root)) return null;

        var folder = file[root.Length..].Split('/')[0];

        return Known.Contains(folder)
            ? folder
            : null;
    }

    private static bool IsInfrastructure(string file) => Infrastructure.Any(file.StartsWith);

    private static int LayerOf(string feature) => Array.FindIndex(Layers, layer => layer.Contains(feature));

    [GeneratedRegex(@"\bFeatures\.(?<name>\w+)")]
    private static partial Regex FeatureName();

    // The host's namespaces: Crawlstone.<Feature> and Components.<Feature>, the latter also without Crawlstone
    [GeneratedRegex(@"(?<![\w.])(?:Crawlstone\.(?:Components\.)?|Components\.)(?<name>\w+)")]
    private static partial Regex HostName();

    // Not the span under way, whose type has the name of a feature
    [GeneratedRegex(@"(?<![\w.])(?!Activity\.Current\b)(?<name>[A-Z]\w+)\.[A-Z]")]
    private static partial Regex ShortName();
}
