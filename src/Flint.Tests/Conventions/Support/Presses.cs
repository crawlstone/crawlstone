using System.Text.RegularExpressions;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions.Support;

// Where a page would run an action twice, or fail on a focus: raw forms and clicks, and a direct focus call. Only the
// components of Components/Ui handle a press themselves, as "<file>:<line>: <what to do>"
public static partial class Presses
{
    private const string Ui = "src/Flint/Components/Ui/";

    private const string FocusExtension = $"{Ui}Primitives/ElementReferenceExtensions.cs";

    // Its click moves the focus and nothing else, so a second one does no harm
    private const string SkipLink = "src/Flint/Components/Shell/ShellLayout.razor";

    public static IEnumerable<string> RawForms() =>
        Outside(StyleSources.MarkupFiles)
            .SelectMany(file => FormLines(Read(file))
                .Select(line => $"{file}:{line}: take <Form OnSubmit>, which submits once"));

    public static IEnumerable<string> RawClicks() =>
        Outside(StyleSources.MarkupFiles)
            .Where(file => file != SkipLink)
            .SelectMany(file => ClickLines(Read(file))
                .Select(line => $"{file}:{line}: take Button, IconButton or RowButton, which start an action once"));

    // A component's markup and code declare its elements together, and an element offered to others counts everywhere
    public static IEnumerable<string> DirectFocusCalls()
    {
        var offered = Components
            .SelectMany(file => OfferedElement().Matches(Read(file)))
            .Select(match => match.Groups["name"].Value)
            .ToList();

        return Components
            .GroupBy(ComponentOf)
            .SelectMany(files => FocusCallsIn([.. files], offered));
    }

    public static bool IsExemptionUsed => ClickLines(Read(SkipLink)).Any();

    // A form that posts without a circuit has no handler and is none of these
    public static IEnumerable<int> FormLines(string markup) =>
        Lines(HandledForm(), markup);

    public static IEnumerable<int> ClickLines(string markup) =>
        Lines(ClickedElement(), markup);

    public static IEnumerable<int> FocusLines(string code, IReadOnlyList<string> offered)
    {
        var text = Markup.WithoutComments(code);
        var declared = DeclaredElement()
            .Matches(text)
            .Select(match => match.Groups["name"].Value);

        HashSet<string> names = [.. declared, .. offered];
        foreach (Match taken in TakenElement().Matches(text))
        {
            if (names.Contains(taken.Groups["from"].Value)) names.Add(taken.Groups["name"].Value);
        }

        return FocusCall()
            .Matches(text)
            .Where(call => names.Contains(call.Groups["name"].Value))
            .Select(call => LineAt(text, call.Index));
    }

    private static IEnumerable<string> Components =>
        StyleSources.MarkupFiles
            .Concat(StyleSources.CodeFiles)
            .Where(file => file != FocusExtension);

    private static IEnumerable<string> FocusCallsIn(IReadOnlyList<string> files, IReadOnlyList<string> offered)
    {
        // The other file of the pair says which names are elements
        var elements = files
            .SelectMany(file => DeclaredElement().Matches(Read(file)))
            .Select(match => match.Groups["name"].Value)
            .Concat(offered)
            .ToList();

        return files.SelectMany(file => FocusLines(Read(file), elements)
            .Select(line => $"{file}:{line}: call FocusIfRenderedAsync, which forgives an element that is gone"));
    }

    private static IEnumerable<string> Outside(IEnumerable<string> files) => files.Where(file => !file.StartsWith(Ui));

    private static string ComponentOf(string file) => file.Replace(".razor.cs", ".razor");

    private static IEnumerable<int> Lines(Regex element, string markup)
    {
        var text = Markup.WithoutComments(markup);
        return element.Matches(text).Select(match => LineAt(text, match.Index));
    }

    private static int LineAt(string text, int index) => text[..index].Count(character => character == '\n') + 1;

    private static string Read(string file) => File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file));

    // Inside a start tag: a quoted value may hold the > of a lambda or a generic
    private const string InTag = """(?:"@\(.*?\)"|"[^"]*"|'[^']*'|[^>"'])*?""";

    [GeneratedRegex($@"<EditForm\b|<form\b{InTag}(?<=\s)@onsubmit\s*=")]
    private static partial Regex HandledForm();

    // An element, whose name starts with a small letter, and no component
    [GeneratedRegex($@"<[a-z][\w-]*\b{InTag}(?<=\s)@onclick\s*=")]
    private static partial Regex ClickedElement();

    // A field, property or parameter, also a dictionary, list or array of them
    [GeneratedRegex(@"\bElementReference(?:\?|\[\]|>)*\s+(?<name>\w+)\s*(?:[;=,){]|=>)")]
    private static partial Regex DeclaredElement();

    [GeneratedRegex(@"\b(?:public|internal|protected)\s[^;=(]*\bElementReference\??\s+(?<name>\w+)\s*[{;=]")]
    private static partial Regex OfferedElement();

    // One element out of a dictionary, or under a new name once it isn't null
    [GeneratedRegex(@"\b(?<from>\w+)(?:\.TryGetValue\([^;]*?\bout\s+var\s+|\s+is\s+\{\s*\}\s+)(?<name>\w+)")]
    private static partial Regex TakenElement();

    [GeneratedRegex(@"\b(?<name>\w+)(?:\[(?:[^\[\]]|\[[^\]]*\])*\])?\s*[!?]?\s*\.FocusAsync\(")]
    private static partial Regex FocusCall();
}
