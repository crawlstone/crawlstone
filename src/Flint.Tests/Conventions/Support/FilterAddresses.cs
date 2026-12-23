using System.Text.RegularExpressions;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions.Support;

// Where a page writes its query itself: built on an address a round trip old, and leading back whoever has left
public static partial class FilterAddresses
{
    private const string Helper = "src/Flint/Components/Ui/Forms/FilterAddress.cs";

    // Takes a word out of the address that asks for a dialog, once and before anybody can press anything
    private const string Exempt = "src/Flint/Features/ApiKeys/Pages/ApiKeysPage.razor.cs";

    public static IEnumerable<string> WrittenElsewhere() =>
        StyleSources
            .MarkupFiles
            .Concat(StyleSources.CodeFiles)
            .Where(file => file is not (Helper or Exempt))
            .SelectMany(file => LinesIn(Read(file))
                .Select(line => $"{file}:{line}: keep the filters with FilterAddress"));

    public static bool IsExemptionUsed => LinesIn(Read(Exempt)).Any();

    public static IEnumerable<int> LinesIn(string code)
    {
        var text = Markup.WithoutComments(code);

        return QueryCall()
            .Matches(text)
            .Select(match => text[..match.Index].Count(sign => sign == '\n') + 1);
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file));

    [GeneratedRegex(@"\bGetUriWithQueryParameters?\b")]
    private static partial Regex QueryCall();
}
