using System.Xml.Linq;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// What the project files of the repository say, so a new project is read without a change here
public static class ProjectFiles
{
    public static IReadOnlyList<string> Names { get; } = [.. Paths().Keys.Order()];

    public static IReadOnlyList<string> TestProjects { get; } = [.. Names.Where(IsTestProject)];

    // A test project by name, the second build of one included
    public static bool IsTestProject(string name) => name.EndsWith(".Tests") || name.Contains(".Tests.");

    public static IReadOnlyList<string> ReferencesOf(string project) =>
        [.. ItemsOf(project, "ProjectReference").Select(path => Path.GetFileNameWithoutExtension(path))];

    public static IReadOnlyList<string> InternalsShownBy(string project) =>
        [.. ItemsOf(project, "InternalsVisibleTo")];

    // The projects whose sources it compiles beside its own
    public static IReadOnlyList<string> SourcesLinkedBy(string project) =>
    [
        .. ItemsOf(project, "Compile")
            .Where(path => path.StartsWith("../"))
            .Select(path => path.Split('/')[1])
            .Distinct()
    ];

    private static IEnumerable<string> ItemsOf(string project, string item) =>
        XDocument.Load(Paths()[project])
            .Descendants(item)
            .Select(element => element.Attribute("Include")!.Value.Replace('\\', '/'));

    private static Dictionary<string, string> Paths() =>
        TestSources
            .FilesUnder(Path.Combine(TestSources.RepositoryDirectory, "src"), "*.csproj")
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path));
}
