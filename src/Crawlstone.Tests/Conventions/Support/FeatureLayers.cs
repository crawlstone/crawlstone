using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// Which feature may name which, each violation as "<file>:<line>: <what to do>"
public static partial class FeatureLayers
{
    // Its imports reach the pages of every feature
    private const string SharedImports = "src/Crawlstone/Components/_Imports.razor";

    private const string Engine = "src/Crawlstone.Engine/";

    private const string Host = "src/Crawlstone/";

    private const string HostComponents = $"{Host}Components/";

    // What the host shares with others, with folders as the host's own
    private const string Shared = "src/Crawlstone.Dashboard/";

    private const string SharedComponents = $"{Shared}Components/";

    // Their folders that are no feature; every other one must have a layer
    private static readonly string[] NoFeature =
    [
        "Common", "Components", "Properties", "Security", "bin", "obj", "wwwroot",
        "Browser", "Formats", "LiveData",
        "Gallery", "Layout", "Pages", "Shared"
    ];

    // The Engine's one folder that is no feature; every other one must have a layer
    private const string EngineShared = "Infrastructure";

    // The deeper ones first, since a file belongs to the first that it lies in
    private static readonly string[] HostRoots = [HostComponents, Host, SharedComponents, Shared];

    private static readonly string[] SharedCode =
    [
        $"{Engine}{EngineShared}/",
        "src/Crawlstone/Security/",
        "src/Crawlstone/Common/Dashboard/"
    ];

    // From the bottom up: a feature names those of the lines below its own
    private static readonly string[][] Layers =
    [
        ["Accounts", "Settings", "Status"],
        ["Audit"],
        ["ApiKeys", "Proxies"],
        ["Fetch"],
        ["Content"],
        ["Extraction"],
        ["Activity"],
        ["Scrape"],
        ["Map", "Search"],
        ["Jobs"],
        ["Firecrawl", "Playground"]
    ];

    public static IReadOnlyList<string> Folders { get; } =
    [
        .. FoldersIn(Engine)
            .Where(folder => folder != EngineShared)
            .Concat(HostRoots.SelectMany(FoldersIn))
            .Except(NoFeature)
            .Distinct()
            .Order()
    ];

    public static IReadOnlyList<string> Known { get; } = [.. Layers.SelectMany(layer => layer).Order()];

    public static IEnumerable<string> Violations(string file, IReadOnlyList<string> lines)
    {
        var properties = PropertiesIn(lines);

        return SourceRules.Code(file, lines)
            .SelectMany(line => NamesIn(file, line.Code, properties)
                .Where(name => !MayName(file, name))
                .Select(name => $"{file}:{line.Number}: {HintFor(file, name)}"));
    }

    private static HashSet<string> PropertiesIn(IReadOnlyList<string> lines) =>
        [
            .. lines
                .Select(line => PropertyName().Match(line))
                .Where(match => match.Success)
                .Select(match => match.Groups["name"].Value)
        ];

    private static IEnumerable<string> FoldersIn(string root) =>
        Directory
            .EnumerateDirectories(Path.Combine(TestSources.RepositoryDirectory, root))
            .Select(folder => Path.GetFileName(folder)!);

    // In full, from Engine or the host's folder on, or by the feature alone, which a sibling namespace may write
    private static IEnumerable<string> NamesIn(string file, string code, HashSet<string> properties) =>
        EngineName()
            .Matches(code)
            .Concat(HostName().Matches(code))
            .Concat(ShortName()
                .Matches(code)
                .Where(match => MayShorten(file) && !IsProperty(match, properties)))
            .Select(match => match.Groups["name"].Value)
            .Where(Known.Contains)
            .Distinct();

    // A property of the file, as Blob.Content, unless what follows is a folder or a type of the feature
    private static bool IsProperty(Match match, HashSet<string> properties)
    {
        var name = match.Groups["name"].Value;
        if (!properties.Contains(name)) return false;

        var next = match.Groups["next"].Value;

        return !HostRoots
            .Append(Engine)
            .Select(root => Path.Combine(TestSources.RepositoryDirectory, root, name, next))
            .Any(path => Directory.Exists(path) || File.Exists($"{path}.cs"));
    }

    // What a feature or shared code may write for a sibling namespace
    private static bool MayShorten(string file) => OwnerOf(file) is not null || IsShared(file);

    private static bool MayName(string file, string named)
    {
        if (IsShared(file) || file == SharedImports) return false;
        if (OwnerOf(file) is not { } owner || owner == named) return true;

        return LayerOf(named) < LayerOf(owner);
    }

    private static string HintFor(string file, string named) =>
        file == SharedImports
            ? $"import {named} in the _Imports.razor of the feature that needs it"
            : HintForCode(file, named);

    private static string HintForCode(string file, string named) =>
        IsShared(file)
            ? $"shared code names no feature: give {named} an interface here to implement"
            : $"{OwnerOf(file)} may not name {named}: put a contract into {OwnerOf(file)} that {named} fulfils";

    // Null for what composes the features: their registration, the shell and the program
    private static string? OwnerOf(string file) => EngineOwnerOf(file) ?? HostOwnerOf(file);

    private static string? EngineOwnerOf(string file)
    {
        if (!file.StartsWith(Engine)) return null;

        var parts = file[Engine.Length..].Split('/');

        return parts.Length > 1 && parts[0] != EngineShared
            ? parts[0]
            : null;
    }

    // Components/<Feature>/ and <Feature>/ of the host and of what it shares
    private static string? HostOwnerOf(string file)
    {
        if (HostRoots.FirstOrDefault(file.StartsWith) is not { } root) return null;

        var folder = file[root.Length..].Split('/')[0];

        return Known.Contains(folder)
            ? folder
            : null;
    }

    private static bool IsShared(string file) => SharedCode.Any(file.StartsWith);

    private static int LayerOf(string feature) => Array.FindIndex(Layers, layer => layer.Contains(feature));

    // The Engine's namespaces: Engine.<Feature>, with or without Crawlstone
    [GeneratedRegex(@"(?<![\w.])(?:Crawlstone\.)?Engine\.(?<name>\w+)")]
    private static partial Regex EngineName();

    // The host's namespaces: Crawlstone.<Feature> and Components.<Feature>, the latter also without Crawlstone
    [GeneratedRegex(@"(?<![\w.])(?:Crawlstone\.(?:Dashboard\.)?(?:Components\.)?|Components\.)(?<name>\w+)")]
    private static partial Regex HostName();

    [GeneratedRegex(@"^\s*public [\w<>?]+ (?<name>[A-Z]\w+) \{ get;")]
    private static partial Regex PropertyName();

    // Not the span under way, whose type has the name of a feature
    [GeneratedRegex(@"(?<![\w.])(?!Activity\.Current\b)(?<name>[A-Z]\w+)\.(?<next>[A-Z]\w*)")]
    private static partial Regex ShortName();
}
