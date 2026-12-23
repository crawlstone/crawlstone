using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// Where a page writes its query itself: built on an address a round trip old, and leading back whoever has left
public static partial class FilterAddresses
{
    private const string Helper = "src/Crawlstone/Components/Ui/Forms/FilterAddress.cs";

    // It goes where somebody just chose to go, and nowhere by itself
    private const string Commands = "src/Crawlstone/Components/Shell/Commands/CommandCenter.razor.cs";

    public static IEnumerable<string> WrittenElsewhere() =>
        StyleSources
            .MarkupFiles
            .Concat(StyleSources.CodeFiles)
            .Where(file => file is not (Helper or Commands))
            .SelectMany(file => LinesIn(Read(file))
                .Select(line => $"{file}:{line}: go there with FilterAddress, which leads nobody back"));

    public static bool IsExemptionUsed => LinesIn(Read(Commands)).Any();

    public static IEnumerable<int> LinesIn(string code)
    {
        var text = Markup.WithoutComments(code);

        return QueryCall()
            .Matches(text)
            .Select(match => text[..match.Index].Count(sign => sign == '\n') + 1);
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file));

    [GeneratedRegex(@"\b(GetUriWithQueryParameters?|NavigateTo)\b")]
    private static partial Regex QueryCall();
}
