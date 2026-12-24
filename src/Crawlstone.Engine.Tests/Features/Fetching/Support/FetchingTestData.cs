using Bogus;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

public class FetchingTestData(Faker faker) : ITestData<FetchingTestData>
{
    public string Title { get; } = faker.Lorem.Sentence();

    // Over what the judge takes for a short page, however short its paragraphs are drawn
    public string Article { get; } = string.Concat(
        faker.Lorem.Paragraphs(40).Split('\n').Select(text => $"<p>{text}</p>"));

    // A page nothing is wrong with
    public string Page => $"<!doctype html><html><head><title>{Title}</title></head><body>{Article}</body></html>";

    // A list its script writes, as quotes.toscrape.com/js has it
    public string Quotes { get; } = QuotesOf(faker);

    // Below the judge's limits
    public string Notice { get; } = faker.Lorem.Sentence(6);

    public string Secret { get; } = faker.Random.AlphaNumeric(24);

    public static FetchingTestData Create(Faker faker) => new(faker);

    private static string QuotesOf(Faker faker)
    {
        var quotes = Enumerable
            .Range(0, 10)
            .Select(_ => $$"""
                { "tags": ["{{faker.Lorem.Word()}}"], "author": { "name": "{{faker.Name.FullName()}}" },
                "text": "\u201c{{faker.Lorem.Sentence(14)}}\u201d" }
                """);

        return $$"""
            var data = [{{string.Join(",\n", quotes)}}];
            for (var i in data) {
                document.write("<div class='quote'><span class='text'>" + data[i]['text'] + "</span></div>");
            }
            """;
    }
}
