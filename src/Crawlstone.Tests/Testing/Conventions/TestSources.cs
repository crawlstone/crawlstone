using System.Reflection;
using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Testing.Conventions;

// Reads every test project's sources and finds the tests in them, so one copy covers all of them
public static partial class TestSources
{
    // The conventions' own sources, whose patterns and test class no rule should read
    private const string ConventionsFolder = "src/Crawlstone.Tests/Testing/Conventions/";

    // The project file passes the directory, since a deterministic build rewrites [CallerFilePath]
    public static string RepositoryDirectory { get; } = typeof(TestSources).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "RepositoryDirectory")
        .Value!;

    // Every *.Tests project, known by its name and not what it declares
    public static IReadOnlyList<string> Projects { get; } =
    [
        .. FilesUnder(RepositoryDirectory, "*.csproj")
            .Select(RelativePath)
            .Where(IsTestProject)
            .Select(FolderOf)
            .Order()
    ];

    // The folders of the projects Crawlstone.slnx builds and tests
    public static IReadOnlyList<string> SolutionProjects { get; } =
    [
        .. SolutionProject()
            .Matches(File.ReadAllText(Path.Combine(RepositoryDirectory, "Crawlstone.slnx")))
            .Select(match => FolderOf(match.Groups["path"].Value))
    ];

    // Every source file of the test projects but the conventions' own, as its path from the repository root
    public static IReadOnlyList<string> Files { get; } = [.. Projects.SelectMany(FilesOf).Order()];

    public static IReadOnlyList<TestMethod> TestMethods { get; } = [.. Files.SelectMany(FindTestMethods)];

    public static string[] Lines(string file) => File.ReadAllLines(Path.Combine(RepositoryDirectory, file));

    public static string ProjectOf(string file) => Projects.Single(project => file.StartsWith($"{project}/"));

    // The project's name, which its namespaces start with
    public static string RootNamespaceOf(string project) => project[(project.LastIndexOf('/') + 1)..];

    public static string InnerPathOf(string file) => file[(ProjectOf(file).Length + 1)..];

    public static bool IsInTesting(string file) => InnerPathOf(file).StartsWith("Testing/");

    // Testing/ holds what all of a project's tests share, a Support/ folder what one slice's tests share
    public static bool IsShared(string file) => IsInTesting(file) || $"/{InnerPathOf(file)}".Contains("/Support/");

    // A declaration the patterns cannot read keeps its whole line as its name, which no naming rule accepts
    public static string NameOf(string declaration) =>
        TestDeclaration().Match(declaration) is { Success: true } match
            ? match.Groups["name"].Value
            : declaration.Trim();

    private static bool IsTestProject(string project) =>
        project.EndsWith(".Tests.csproj");

    private static IEnumerable<string> FilesOf(string project) =>
        FilesUnder(Path.Combine(RepositoryDirectory, project), "*")
            .Where(path => path.EndsWith(".cs") || path.EndsWith(".razor"))
            .Select(RelativePath)
            .Where(path => !path.StartsWith(ConventionsFolder));

    // Every file below the directory that matches, skipping build output and hidden folders such as .git
    public static IEnumerable<string> FilesUnder(string directory, string pattern)
    {
        var below = Directory.EnumerateDirectories(directory)
            .Where(folder => !IsBuildOrHidden(Path.GetFileName(folder)))
            .SelectMany(folder => FilesUnder(folder, pattern));

        return Directory.EnumerateFiles(directory, pattern).Concat(below);
    }

    private static bool IsBuildOrHidden(string folder) =>
        folder is "bin" or "obj" or "node_modules" || folder.StartsWith('.');

    public static string RelativePath(string path) =>
        Path.GetRelativePath(RepositoryDirectory, path).Replace('\\', '/');

    private static string FolderOf(string path) => path[..path.LastIndexOf('/')];

    private static IEnumerable<TestMethod> FindTestMethods(string file)
    {
        var lines = Lines(file);
        var type = file.EndsWith(".razor")
            ? RazorType(file, lines)
            : CSharpType(lines);

        if (type is not { } declared) yield break;

        for (var index = 0; index < lines.Length; index++)
        {
            if (!TestAttribute().IsMatch(lines[index])) continue;

            var declaration = Array.FindIndex(lines, index, line => Member().IsMatch(line));
            if (declaration < 0) yield break;

            yield return new TestMethod(
                File: file,
                Line: declaration + 1,
                Namespace: declared.Namespace,
                Class: declared.Class,
                Name: NameOf(lines[declaration])
            );
        }
    }

    private static (string Namespace, string Class)? CSharpType(string[] lines)
    {
        var nameSpace = lines.Select(line => Namespace().Match(line)).FirstOrDefault(match => match.Success);
        var type = lines.Select(line => TestClass().Match(line)).FirstOrDefault(match => match.Success);
        if (nameSpace is null || type is null) return null;

        return (nameSpace.Groups["name"].Value, type.Groups["name"].Value);
    }

    // A .razor file is the class named after it, in its folder's namespace unless @namespace names another
    private static (string Namespace, string Class) RazorType(string file, string[] lines)
    {
        var declared = lines.Select(line => RazorNamespace().Match(line)).FirstOrDefault(match => match.Success);
        var path = $"{RootNamespaceOf(ProjectOf(file))}/{InnerPathOf(file)}";
        var folder = FolderOf(path).Replace('/', '.');

        return (declared?.Groups["name"].Value ?? folder, Path.GetFileNameWithoutExtension(file));
    }

    [GeneratedRegex(@"<Project Path=""(?<path>[^""]+)""")]
    private static partial Regex SolutionProject();

    [GeneratedRegex(@"^namespace (?<name>[\w.]+);")]
    private static partial Regex Namespace();

    [GeneratedRegex(@"^@namespace (?<name>[\w.]+)")]
    private static partial Regex RazorNamespace();

    [GeneratedRegex(@"^public (sealed |abstract |partial )*class (?<name>\w+)")]
    private static partial Regex TestClass();

    // Other attributes may come first on the line
    [GeneratedRegex(@"^\s*(\[.*\]\s*)?\[(Fact|Theory)\b")]
    public static partial Regex TestAttribute();

    // The first line of a member, after a test's attributes or on the line that holds them
    [GeneratedRegex(@"^\s*(\[.*\]\s*)?(public|internal|protected|private|static|async)\b")]
    public static partial Regex Member();

    [GeneratedRegex(@"^\s*(\[.*\]\s*)?public (async )?(Task|void|ValueTask) (?<name>\w+)\(")]
    private static partial Regex TestDeclaration();
}
