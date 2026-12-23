using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// A DeferredFocus counts the renders of its component: one that hears of none, or of half, never moves or moves early
public static partial class DeferredFocuses
{
    private const string Itself = "src/Crawlstone/Components/Ui/Primitives/DeferredFocus.cs";

    private static readonly string[] Calls = ["RenderBegins", "RenderShown"];

    public static IEnumerable<string> Components =>
        StyleSources
            .MarkupFiles
            .Concat(StyleSources.CodeFiles)
            .Where(file => file != Itself && FieldsIn(Read(file)).Any())
            .Select(ComponentOf)
            .Distinct();

    public static IEnumerable<string> Uncounted() =>
        Components.SelectMany(component => MissingIn(SourceOf(component))
            .Select(call => $"{component}: call {call}() for its DeferredFocus, in the markup or after the render"));

    // Each call the source lacks for a field of its own, as in "_focus.RenderShown"
    public static IEnumerable<string> MissingIn(string code)
    {
        var text = Markup.WithoutComments(code);

        return FieldsIn(text)
            .SelectMany(field => Calls.Select(call => $"{field}.{call}"))
            .Where(call => !Regex.IsMatch(text, $@"(?<![\w.]){Regex.Escape(call)}\(\)"));
    }

    private static IEnumerable<string> FieldsIn(string code) =>
        Declaration()
            .Matches(Markup.WithoutComments(code))
            .Select(match => match.Groups["field"].Value);

    private static string ComponentOf(string file) =>
        file.EndsWith(".razor.cs", StringComparison.Ordinal)
            ? file[..^3]
            : file;

    // A component's markup and code count as one
    private static string SourceOf(string component) =>
        string.Join('\n', new[] { component, $"{component}.cs" }
            .Where(file => File.Exists(Path.Combine(TestSources.RepositoryDirectory, file)))
            .Select(Read));

    private static string Read(string file) => File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file));

    [GeneratedRegex(@"\bDeferredFocus\??\s+(?<field>\w+)")]
    private static partial Regex Declaration();
}
