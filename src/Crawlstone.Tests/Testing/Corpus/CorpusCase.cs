using System.Text.Json;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Testing.Corpus;

// Testing/Corpus/<name>: input.html as a server would send it, options.json and the Markdown expected of it
public sealed record CorpusCase(string Url, string ContentType)
{
    private static readonly string Root =
        Path.Combine(TestSources.RepositoryDirectory, "src", "Crawlstone.Tests", "Testing", "Corpus");

    public bool MainOnly { get; init; } = true;

    public IReadOnlyList<string> Include { get; init; } = [];

    public IReadOnlyList<string> Exclude { get; init; } = [];

    public static IEnumerable<string> Names =>
        Directory
            .GetDirectories(Root)
            .Select(directory => Path.GetFileName(directory))
            .Order(StringComparer.Ordinal);

    public static CorpusCase Read(string name)
    {
        var json = File.ReadAllText(Path.Combine(Root, name, "options.json"));

        return JsonSerializer.Deserialize<CorpusCase>(json, JsonSerializerOptions.Web)!;
    }

    public static string ExpectedOf(string name)
    {
        var path = Path.Combine(Root, name, "expected.md");

        return File.Exists(path)
            ? File.ReadAllText(path)
            : "";
    }

    public static void WriteActual(string name, string markdown) =>
        File.WriteAllText(Path.Combine(Root, name, "actual.md"), markdown);

    public FetchedPage Page(string name)
    {
        var url = new Uri(Url);

        return new FetchedPage(
            RequestedUrl: url,
            FinalUrl: url,
            StatusCode: 200,
            ContentType: ContentType,
            Headers: new Dictionary<string, string>(),
            Body: File.ReadAllBytes(Path.Combine(Root, name, "input.html")),
            DeclaredEncoding: null,
            IsRendered: false,
            Screenshot: null,
            Actions: null);
    }

    public ContentOptions Options() =>
        new()
        {
            MainOnly = MainOnly,
            Include = Include,
            Exclude = Exclude
        };
}
