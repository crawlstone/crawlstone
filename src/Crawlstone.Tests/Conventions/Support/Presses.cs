using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// Where a page would run an action twice, or fail on a focus: raw forms and presses, a click on a submit button,
// and a direct focus call. Only the
// components of Components/Ui handle a press themselves, as "<file>:<line>: <what to do>"
public static partial class Presses
{
    private const string Ui = "src/Crawlstone/Components/Ui/";

    private const string FocusExtension = $"{Ui}Primitives/ElementReferenceExtensions.cs";

    private const string SubmitType = "ButtonType.Submit";

    // The skip link's click moves the focus and nothing else, so a second one does no harm
    private const string SkipLink = "src/Crawlstone/Components/Shell/ShellLayout.razor";

    private const string SkipHandler = "SkipToContentAsync";

    // Each of them is a press, also one that comes before the click or after two of them
    private static readonly string[] PressEvents =
    [
        "onclick", "ondblclick", "onmousedown", "onmouseup", "onpointerdown", "onpointerup", "ontouchstart", "ontouchend"
    ];

    // Their Save can go over somebody else's change, worth a second lock beside presses.js: they keep the button's click
    public static readonly IReadOnlyList<string> SubmitClicksKept =
    [
        "src/Crawlstone/Features/Proxies/Pages/ProxyEditor.razor",
        "src/Crawlstone/Features/Settings/Pages/SettingRow.razor"
    ];

    public static IEnumerable<string> RawForms() =>
        Outside(StyleSources.MarkupFiles)
            .SelectMany(file => FormLines(Read(file))
                .Select(line => $"{file}:{line}: take <Form OnSubmit>, which submits once"));

    public static IEnumerable<string> RawClicks() =>
        Outside(StyleSources.MarkupFiles)
            .SelectMany(file => Handled(Read(file))
                .Where(press => !IsSkipLink(file, press.Handler))
                .Select(press => press.Line)
                .Distinct()
                .Select(line => $"{file}:{line}: take OnClick of Button, IconButton or RowButton, which starts it once"));

    public static IEnumerable<string> SubmitClicks() =>
        Outside(StyleSources.MarkupFiles)
            .Where(file => !SubmitClicksKept.Contains(file))
            .SelectMany(file => SubmitClickLines(Read(file))
                .Select(line => $"{file}:{line}: a submit button's OnClick has no gate: take the Form's OnSubmit"));

    public static IEnumerable<string> SubmitClicksGone() =>
        SubmitClicksKept
            .Where(file => !SubmitClickLines(Read(file)).Any())
            .Select(file => $"{file}: breaks the rule no more, so take it off the list");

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

    public static bool IsExemptionUsed => Handled(Read(SkipLink)).Any(press => IsSkipLink(SkipLink, press.Handler));

    // A form that posts without a circuit has no handler and is none of these
    public static IEnumerable<int> FormLines(string markup) =>
        StartTag
            .In(markup)
            .Where(tag => tag.Name == "EditForm" || tag.HandlerOf("onsubmit") is not null)
            .Select(tag => tag.Line);

    // On a component too, which may pass its attributes on to an element
    public static IEnumerable<int> ClickLines(string markup) =>
        Handled(markup)
            .Select(press => press.Line)
            .Distinct();

    public static IEnumerable<int> SubmitClickLines(string markup) =>
        StartTag
            .In(markup)
            .Where(tag => tag.ValueOf("Type")?.Contains(SubmitType) == true && tag.ValueOf("OnClick") is not null)
            .Select(tag => tag.Line);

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

    private static bool IsSkipLink(string file, string handler) => file == SkipLink && handler == SkipHandler;

    private static IEnumerable<(int Line, string Handler)> Handled(string markup) =>
        StartTag
            .In(markup)
            .SelectMany(tag => PressEvents
                .Select(tag.HandlerOf)
                .OfType<string>()
                .Select(handler => (tag.Line, handler)));

    private static int LineAt(string text, int index) => text[..index].Count(character => character == '\n') + 1;

    private static string Read(string file) => File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file));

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
