using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Testing.Conventions;

// Every violation reads "<file>:<line>: <what>: <what to do>", so an editor jumps to it and nobody looks the rule up
public static partial class ConventionViolations
{
    private const int Columns = 120;

    private const string NamingHint = "name it Given_<state>_<outcome>, declared public void, Task or ValueTask";

    private const string GateHint = "order the work with a TaskCompletionSource gate";

    // What a test never writes and what it writes instead, the clock aside: BannedSymbols.txt bans it everywhere
    public static IReadOnlyDictionary<string, BannedCall> BannedCalls { get; } =
        new Dictionary<string, BannedCall>
        {
            ["Task.Delay"] = new(new(@"\bTask\.Delay\("), GateHint),
            ["Thread.Sleep"] = new(new(@"\bThread\.Sleep\("), GateHint),
            ["#region"] = new(new(@"^\s*#(end)?region\b"), "order the members instead of folding them"),
            ["new Faker"] = new(
                Pattern: new(@"\bnew\s+(Bogus\.)?Faker\b|\bFaker(<[^>]+>)?\s+\w+\s*=\s*new\("),
                Hint: "take the value from Data, the catalog seeded per test",
                WrappedInTesting: true
            ),
            ["raw cancellation token"] = new(
                Pattern: new(@"TestContext\.Current\.CancellationToken"),
                Hint: "use Ct from the test base",
                WrappedInTesting: true
            ),
            // The one factory there is ends a host whose start failed
            ["raw host"] = new(
                Pattern: new(
                    @"\bAlbaHost\.For\b|\bnew\s+AlbaHost\b"
                    + @"|(?<!\bFailingStartFactory\s*:\s*)\bWebApplicationFactory<"),
                Hint: "start it with TestHost, or it stays in memory for the rest of the run",
                WrappedInTesting: true
            ),
            ["raw tracked invoke"] = new(
                Pattern: new(@"\bHost\.InvokeMessageAndWaitAsync\("),
                Hint: "use the base's tracked helper",
                WrappedInTesting: true
            ),
            ["raw projection wait"] = new(
                Pattern: new(@"\bHost\.WaitForNonStaleProjectionDataAsync\("),
                Hint: "use the base's projection wait",
                WrappedInTesting: true
            ),
            ["numeric wait timeout"] = new(
                Pattern: new(
                    @"\b(WaitAsync|WaitForStateAsync|Timeout)\([^;]*"
                    + @"(TimeSpan\.From\w+\(|\d+\.(Seconds|Minutes)\(\))"),
                Hint: "take the timeout from the shared Timeouts"
            ),
            ["chained assertion"] = new(
                Pattern: new(@"\.(And|Which|Subject)\b(?!\s*\()"),
                Hint: "one assertion per statement, a recurring check becomes an .Assert helper"
            )
        };

    // Every test whose name is neither Given_<state>_<outcome> nor the outcome alone
    public static IEnumerable<string> Names() =>
        TestSources.TestMethods
            .Where(method => !IsWellNamed(method))
            .Select(method => $"{method.File}:{method.Line}: {method.Name}: {NamingHint}");

    // Every test whose declaration line runs past 120 columns
    public static IEnumerable<string> LongDeclarations() =>
        TestSources.TestMethods
            .Where(method => TestSources.Lines(method.File)[method.Line - 1].Length > Columns)
            .Select(method => $"{method.File}:{method.Line}: {method.Name}: name only the state and the outcome");

    // Every test class that does not live in <Project>/<Namespace folder>/<Class>.cs or .razor
    public static IEnumerable<string> Misplaced() =>
        TestSources.TestMethods
            .Where(method => method.File != ExpectedFile(method))
            .Select(method => $"{method.File}: {method.Namespace}.{method.Class}: move it to {ExpectedFile(method)}")
            .Distinct();

    // Every banned call, but one the shared Testing/ wraps where it wraps it
    public static IEnumerable<string> Banned(string call) =>
        TestSources.Files
            .Where(file => !IsWrappedIn(file, BannedCalls[call]))
            .SelectMany(file => Numbered(TestSources.Lines(file))
                .Where(line => BannedCalls[call].Pattern.IsMatch(line.Text))
                .Select(line => $"{file}:{line.Number}: {call}: {BannedCalls[call].Hint}"));

    // Every test class in Testing/ or a Support/ folder, which hold only what tests share
    public static IEnumerable<string> TestsInSharedFolders() =>
        TestSources.TestMethods
            .Where(method => TestSources.IsShared(method.File))
            .Select(method => $"{method.File}: {method.Namespace}.{method.Class}: move it to its slice's folder")
            .Distinct();

    // Every comment in a test body but Arrange, Act, Assert and Act & Assert, behind a statement or in /* */ too
    public static IEnumerable<string> Comments() =>
        TestSources.Files.SelectMany(file => TestBodies(TestSources.Lines(file))
            .SelectMany(body => body.Lines
                .Where(line => IsForeignComment(line.Text))
                .Select(line => $"{file}:{line.Number}: {body.Name}: say it in the test's name or its data")));

    // Everything but a test class declared outside Testing/ and the slices' Support/ folders
    public static IEnumerable<string> SupportOutsideSupport() =>
        TestSources.Files
            .Where(file => file.EndsWith(".cs") && !TestSources.IsShared(file))
            .SelectMany(file => Numbered(TestSources.Lines(file))
                .Select(line => (line.Number, Type: TopLevelType().Match(line.Text).Groups["name"].Value))
                .Where(line => line.Type.Length > 0 && !line.Type.EndsWith("Tests"))
                .Select(line => $"{file}:{line.Number}: {line.Type}: move it to Testing/ or a Support/ folder"));

    private static IEnumerable<(int Number, string Text)> Numbered(string[] lines) =>
        lines.Select((line, index) => (index + 1, line));

    private static bool IsWrappedIn(string file, BannedCall banned) =>
        banned.WrappedInTesting && TestSources.IsInTesting(file);

    private static bool IsWellNamed(TestMethod method)
    {
        var subject = method.Class.Replace("Tests", "");

        return WellFormedName().IsMatch(method.Name)
            && !method.Name.StartsWith("When_")
            && !method.Name.StartsWith($"{subject}_");
    }

    private static string ExpectedFile(TestMethod method)
    {
        var project = TestSources.ProjectOf(method.File);
        var name = TestSources.RootNamespaceOf(project);
        var folder = method.Namespace switch
        {
            var root when root == name => "",
            var inner when inner.StartsWith($"{name}.") => $"{inner[(name.Length + 1)..].Replace('.', '/')}/",
            var outer => $"{outer.Replace('.', '/')}/"
        };

        return $"{project}/{folder}{method.Class}{Path.GetExtension(method.File)}";
    }

    // A pragma keeps its reason beside it, and what a string holds is no comment
    private static bool IsForeignComment(string line)
    {
        var code = Literal().Replace(line, "\"\"").Trim();

        return Comment().IsMatch(code)
            && !code.StartsWith("#pragma")
            && code is not ("// Arrange" or "// Act" or "// Assert" or "// Act & Assert");
    }

    // A [Fact] or [Theory] method from its declaration to the brace that closes it, or to an expression body's ;
    private static IEnumerable<(string Name, List<(int Number, string Text)> Lines)> TestBodies(string[] lines)
    {
        for (var index = 0; index < lines.Length; index++)
        {
            if (!TestSources.TestAttribute().IsMatch(lines[index])) continue;

            var declaration = Array.FindIndex(lines, index, line => TestSources.Member().IsMatch(line));
            if (declaration < 0) yield break;

            var body = new List<(int, string)>();
            var depth = 0;
            var opened = false;

            for (index = declaration; index < lines.Length; index++)
            {
                depth += lines[index].Count(character => character == '{');
                depth -= lines[index].Count(character => character == '}');
                opened |= depth > 0;
                body.Add((index + 1, lines[index]));

                if (opened ? depth == 0 : lines[index].TrimEnd().EndsWith(';')) break;
            }

            yield return (TestSources.NameOf(lines[declaration]), body);
        }
    }

    [GeneratedRegex(@"^(Given_)?[A-Z][A-Za-z0-9]*(_[A-Za-z0-9]+)*$")]
    private static partial Regex WellFormedName();

    // Top-level types start in the first column, nested ones are indented
    [GeneratedRegex(
        @"^(public |internal |file )?((sealed|static|abstract|partial) )*"
        + @"(class|record|struct|interface|enum) (?<name>\w+)")]
    private static partial Regex TopLevelType();

    // A character or a string, whose text is no code
    [GeneratedRegex(@"'(?:[^'\\]|\\.)+'|""(?:[^""\\]|\\.)*""")]
    private static partial Regex Literal();

    [GeneratedRegex(@"//|/\*")]
    private static partial Regex Comment();
}
