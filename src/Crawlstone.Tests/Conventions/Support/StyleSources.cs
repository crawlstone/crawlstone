using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// The stylesheets and markup of the app, and every raw value or stray style in them outside the tokens file
public static class StyleSources
{
    public const string TokensFile = "src/Crawlstone.Ui/wwwroot/css/tokens.css";

    private const string Hint = "take a token from src/Crawlstone.Ui/wwwroot/css/tokens.css (ui-rules §3)";

    public static IReadOnlyList<string> Stylesheets { get; } =
    [
        .. FilesOfKind(".css").Where(file => file != TokensFile)
    ];

    public static IReadOnlyList<string> MarkupFiles { get; } =
    [
        .. FilesOfKind(".razor").Concat(FilesOfKind(".html")).Order()
    ];

    public static IReadOnlyList<string> CodeFiles { get; } = [.. FilesOfKind(".cs")];

    // Every raw value in a declaration of a stylesheet, at any depth, custom properties included
    public static IEnumerable<string> InStylesheets() =>
        Stylesheets.SelectMany(file => Css
            .Declarations(Read(file))
            .SelectMany(declaration => RawValues.In(declaration.Value)
                .Select(raw => $"{file}:{declaration.Line}: {raw}: {Hint}")));

    // Every rule inside a rule; the scan and Blazor's scoping both expect flat rules
    public static IEnumerable<string> NestedRules() =>
        Stylesheets.SelectMany(file => Css
            .NestedRuleLines(Read(file))
            .Select(line => $"{file}:{line}: a nested rule: write it as a rule of its own"));

    // An expression in the value stands for a number, so a unit written after it counts as raw
    public static IEnumerable<string> InStyleAttributes() =>
        MarkupFiles.SelectMany(file => Markup
            .StyleAttributes(Read(file))
            .SelectMany(attribute => RawValues.In(StyleExpressions.Filled(attribute.Value))
                .Select(raw => $"{file}:{attribute.Line}: {raw}: {Hint}")));

    // A declaration a component builds in C#, for a style attribute that names a property ("@SizeStyle")
    public static IEnumerable<string> InStyleStrings() =>
        CodeFiles
            .Concat(MarkupFiles.Where(file => file.EndsWith(".razor")))
            .SelectMany(file => StyleExpressions
            .DeclarationsIn(CSharpOf(file, SourceFiles.Lines(file)))
            .SelectMany(declaration => RawValues.In(declaration.Value)
                    .Select(raw => $"{file}:{declaration.Line}: {raw}: {Hint}")));

    // A .cs file whole, and of a component its @code
    public static string CSharpOf(string file, IReadOnlyList<string> lines) =>
        string.Join('\n', file.EndsWith(".razor") ? Markup.InCodeBlocks(lines) : lines);

    public static IEnumerable<string> InPaintAttributes() =>
        MarkupFiles.SelectMany(file => Markup
            .PaintAttributes(Read(file))
            .SelectMany(attribute => RawValues.ColorsIn(attribute.Value)
                .Select(raw => $"{file}:{attribute.Line}: {raw}: {Hint}")));

    public static IEnumerable<string> StyleElements() =>
        MarkupFiles.SelectMany(file => Markup
            .StyleElementLines(Read(file))
            .Select(line => $"{file}:{line}: a style element: move its rules to the component's .razor.css"));

    private static IEnumerable<string> FilesOfKind(string extension) =>
        SourceFiles
            .OfKind($"*{extension}")
            .Order();

    private static string Read(string file) => File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file));
}
