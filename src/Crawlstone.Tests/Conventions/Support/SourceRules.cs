using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Conventions.Support;

// The rules of csharp-code-structure a pattern can see, each violation as "<file>:<line>: <what to do>"
public static partial class SourceRules
{
    private const int Columns = 120;

    private const int CompositionRootLines = 20;

    private const int Parameters = 4;

    // Of a component its C# is read; the rules about a file's types and namespace find nothing there
    public static IEnumerable<string> Violations(string file, IReadOnlyList<string> lines) =>
        file.EndsWith(".razor")
            ? RulesOver(file, Markup.InCodeBlocks(lines))
            : RulesOver(file, lines);

    private static IEnumerable<string> RulesOver(string file, IReadOnlyList<string> lines) =>
    [
        .. LongLines(file, lines),
        .. Regions(file, lines),
        .. NullComparisons(file, lines),
        .. CommentBlocks(file, lines),
        .. CollapsedSummaries(file, lines),
        .. MarkdownInDocs(file, lines),
        .. HiddenDocs(file, lines),
        .. MisplacedTypes(file, lines),
        .. MisplacedNamespaces(file, lines),
        .. LongCompositionRoots(file, lines),
        .. StaticServices(file, lines),
        .. LongParameterLists(file, lines)
    ];

    private static IEnumerable<string> LongLines(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Where(line => line.Text.Length > Columns)
            .Select(line => $"{file}:{line.Number}: break the line within {Columns} columns");

    private static IEnumerable<string> Regions(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Where(line => Region().IsMatch(line.Text))
            .Select(line => $"{file}:{line.Number}: order the members instead of folding them");

    private static IEnumerable<string> NullComparisons(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Where(line => NullComparison().IsMatch(CodeOf(line.Text)))
            .Select(line => $"{file}:{line.Number}: compare with `is null` or `is not null`");

    private static IEnumerable<string> CommentBlocks(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Skip(1)
            .Where(line => Comment().IsMatch(line.Text) && Comment().IsMatch(lines[line.Number - 2]))
            .Select(line => $"{file}:{line.Number}: say it in one comment line");

    private static IEnumerable<string> CollapsedSummaries(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Where(line => CollapsedSummary().IsMatch(line.Text))
            .Select(line => $"{file}:{line.Number}: put the summary's tags on lines of their own");

    private static IEnumerable<string> MarkdownInDocs(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Where(line => Documentation().IsMatch(line.Text) && line.Text.Contains('`'))
            .Select(line => $"{file}:{line.Number}: write <c> or <see cref> instead of backticks");

    private static IEnumerable<string> HiddenDocs(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Where(line => Hidden().IsMatch(line.Text) && IsDocumented(lines, line.Number - 1))
            .Select(line => $"{file}:{line.Number}: say it in a `//` line, XML docs are for public code");

    private static bool IsDocumented(IReadOnlyList<string> lines, int index)
    {
        var above = lines
            .Take(index)
            .Reverse()
            .SkipWhile(line => line.TrimStart().StartsWith('['))
            .FirstOrDefault("");

        return Documentation().IsMatch(above);
    }

    // Top level is the first column. Beside the file's own type others start with its name; a partial may add .<Part>
    private static IEnumerable<string> MisplacedTypes(string file, IReadOnlyList<string> lines)
    {
        // A code-behind also holds the types of its component alone
        if (file.EndsWith(".razor.cs")) return [];

        var own = Path.GetFileName(file).Split('.')[0];
        var types = Numbered(lines)
            .Select(line => (line.Number, Name: TopLevelType().Match(line.Text).Groups["name"].Value))
            .Where(type => type.Name.Length > 0)
            .ToList();

        var hasOwn = types.Any(type => type.Name == own);

        return types
            .Where(type => type.Name != own && !(hasOwn && type.Name.StartsWith(own)))
            .Select(type => $"{file}:{type.Number}: move {type.Name} to a file named after it");
    }

    private static IEnumerable<string> MisplacedNamespaces(string file, IReadOnlyList<string> lines) =>
        Numbered(lines)
            .Select(line => (line.Number, Name: Namespace().Match(line.Text).Groups["name"].Value))
            .Where(line => line.Name.Length > 0 && line.Name != SourceFiles.NamespaceOf(file))
            .Select(line => $"{file}:{line.Number}: declare {SourceFiles.NamespaceOf(file)}, the file's folder");

    private static IEnumerable<string> LongCompositionRoots(string file, IReadOnlyList<string> lines)
    {
        if (!file.EndsWith("/Program.cs") || lines.Count <= CompositionRootLines) return [];

        return [$"{file}:{CompositionRootLines + 1}: move the registration into its feature's Add<Feature>()"];
    }

    // Wolverine passes services to static endpoints and handlers, and generated log methods take their logger
    private static IEnumerable<string> StaticServices(string file, IReadOnlyList<string> lines)
    {
        if (HandlerFile().IsMatch(file)) return [];

        return Signatures(lines)
            .Where(signature => signature is { IsStatic: true, IsPartial: false } && signature.Parameters.Any(Service().IsMatch))
            .Select(signature => $"{file}:{signature.Number}: give {signature.Name} a class that has its service");
    }

    private static IEnumerable<string> LongParameterLists(string file, IReadOnlyList<string> lines) =>
        Signatures(lines)
            .Where(signature => signature.Parameters.Count(IsCounted) > Parameters)
            .Select(signature => $"{file}:{signature.Number}: give {signature.Name} a record for its parameters");

    private static bool IsCounted(string parameter) => !parameter.Contains(nameof(CancellationToken));

    private static IEnumerable<SourceSignature> Signatures(IReadOnlyList<string> lines)
    {
        var text = string.Join('\n', lines);

        return Method()
            .Matches(text)
            .Select(match => new SourceSignature(
                Number: text[..match.Index].Count(character => character == '\n') + 1,
                Name: match.Groups["name"].Value,
                IsStatic: match.Groups["modifiers"].Value.Contains("static"),
                IsPartial: match.Groups["modifiers"].Value.Contains("partial"),
                Parameters: ParametersOf(match.Groups["parameters"].Value)
            ));
    }

    // A comma inside a type argument list, a tuple or a default value separates no parameters
    private static IReadOnlyList<string> ParametersOf(string list) =>
        string.IsNullOrWhiteSpace(list)
            ? []
            : ParameterSeparator().Split(list);

    private static IEnumerable<(int Number, string Text)> Numbered(IReadOnlyList<string> lines) =>
        lines.Select((line, index) => (index + 1, line));

    // The lines without what comments hold, and in C# strings; an attribute of a component may be code
    public static IEnumerable<(int Number, string Code)> Code(string file, IReadOnlyList<string> lines)
    {
        if (!file.EndsWith(".razor")) return Numbered(Without(CommentOrText(), lines));

        var code = Markup.InCodeBlocks(lines);
        var markup = Without(MarkupComment(), [.. lines.Select((line, index) => code[index].Length > 0 ? "" : line)]);
        var csharp = Without(CommentOrText(), code);

        return Numbered([.. markup.Zip(csharp, string.Concat)]);
    }

    private static IReadOnlyList<string> Without(Regex hidden, IReadOnlyList<string> lines) =>
        hidden.Replace(string.Join('\n', lines), KeepLines).Split('\n');

    private static string KeepLines(Match match) => new('\n', match.Value.Count(character => character == '\n'));

    // What a string or a comment holds is no code
    private static string CodeOf(string line)
    {
        var code = Literal().Replace(line, "\"\"");
        var comment = code.IndexOf("//", StringComparison.Ordinal);

        return comment < 0
            ? code
            : code[..comment];
    }

    // Raw, verbatim and plain strings, characters, and comments, whichever begins first
    [GeneratedRegex(
        """
        (?<quotes>"{3,})[\s\S]*?\k<quotes>
        |(\$@|@\$?)"([^"]|"")*"
        |"(\\.|[^"\\\n])*"
        |'(\\.|[^'\\\n])+'
        |//[^\n]*
        |/\*[\s\S]*?\*/
        |@\*[\s\S]*?\*@
        """,
        RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex CommentOrText();

    [GeneratedRegex(@"@\*[\s\S]*?\*@|<!--[\s\S]*?-->|/\*[\s\S]*?\*/|(?<=^\s*)//[^\n]*", RegexOptions.Multiline)]
    private static partial Regex MarkupComment();

    [GeneratedRegex(@"^\s*#(end)?region\b")]
    private static partial Regex Region();

    [GeneratedRegex(@"[!=]=\s*null\b|\bnull\s*[!=]=")]
    private static partial Regex NullComparison();

    // `//` alone, since a documentation comment starts with `///`
    [GeneratedRegex(@"^\s*//(?!/)")]
    private static partial Regex Comment();

    [GeneratedRegex(@"^\s*///")]
    private static partial Regex Documentation();

    [GeneratedRegex(@"^\s*///.*(<summary>\s*\S|\S\s*</summary>)")]
    private static partial Regex CollapsedSummary();

    [GeneratedRegex(@"^\s*(private|internal) ")]
    private static partial Regex Hidden();

    [GeneratedRegex(
        @"^(public |internal )?((sealed|static|abstract|partial|readonly) )*"
        + @"(record struct|record|class|struct|interface|enum) (?<name>\w+)")]
    private static partial Regex TopLevelType();

    [GeneratedRegex(@"^namespace (?<name>[\w.]+);")]
    private static partial Regex Namespace();

    [GeneratedRegex(@"(Endpoint|Handler)s?\.cs$")]
    private static partial Regex HandlerFile();

    [GeneratedRegex(@"^\s*(this )?(IDocumentSession|IQuerySession|IDocumentStore|HttpClient|TimeProvider|ILogger)\b")]
    private static partial Regex Service();

    // A return type before the name tells a method from a constructor
    [GeneratedRegex(
        @"^[ ]{4,}(?<modifiers>(?>((public|internal|protected|private|static|async|override|virtual|abstract|sealed"
        + @"|partial|new|extern)[ ])+))(?!record\b|class\b|struct\b)[^\s=;{][^=;{(\n]*[ ](?<name>\w+)(<[^>()\n]*>)?"
        + @"\((?<parameters>(?:[^()]|\((?:[^()]|\([^()]*\))*\))*)\)",
        RegexOptions.Multiline)]
    private static partial Regex Method();

    [GeneratedRegex(@",(?![^<]*>)(?![^(]*\))(?![^\[]*\])")]
    private static partial Regex ParameterSeparator();

    // A character or a string, whose text is no code
    [GeneratedRegex(@"'(?:[^'\\]|\\.)+'|""(?:[^""\\]|\\.)*""")]
    private static partial Regex Literal();
}
