using System.Text.RegularExpressions;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// Where a page writes its query itself: built on an address a round trip old, and leading back whoever has left
public static partial class FilterAddresses
{
    private const string Helper = "src/Crawlstone.Ui/Forms/Filters/FilterAddress.cs";

    // Its code goes where somebody just chose to go, and nowhere by itself
    private const string Commands = "src/Crawlstone.Dashboard/Components/Layout/CommandCenter.razor";

    public static IEnumerable<string> WrittenElsewhere() =>
        StyleSources
            .MarkupFiles
            .Concat(StyleSources.CodeFiles)
            .Where(file => file is not Helper)
            .SelectMany(file => LinesIn(CheckedPartOf(file))
                .Select(line => $"{file}:{line}: go there with FilterAddress, which leads nobody back"));

    public static bool IsExemptionUsed => LinesIn(Read(Commands)).Any();

    private static string CheckedPartOf(string file) =>
        file == Commands
            ? Read(file).Split("@code {")[0]
            : Read(file);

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
