using Bogus;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

public class ScrapingTestData(Faker faker) : ITestData<ScrapingTestData>
{
    private static readonly string[] Titles = ["Zirbenholz im Winter", "Wanderwege am Dachstein", "Käse aus dem Pinzgau"];

    public string Title { get; } = faker.PickRandom(Titles);

    public string Text { get; } = $"Preisliste {faker.Random.AlphaNumeric(8)}";

    public string Changed { get; } = $"Neue Preise {faker.Random.AlphaNumeric(8)}";

    public string Secret { get; } = $"geheim-{faker.Random.AlphaNumeric(12)}";

    public string Page =>
        $"""
        <html><head><title>{Title}</title><script>secretScript()</script></head>
        <body><main><h1>{Title}</h1><p>{Text}</p><a href="/next">Weiter</a><img src="/a.png" alt="Bild"></main></body>
        </html>
        """;

    // Panels a script would show, which the cleaning drops
    public string Lost => $"<body><div aria-hidden=\"true\"><p>{Text}</p></div><div aria-hidden=\"true\"><p>{Changed}</p></div></body>";

    // Two late parts in React's form, each with a script that would move it to its placeholder
    public string Streamed =>
        $"""
        <body><main><h1>{Title}</h1><!--$?--><template id="B:0"></template><!--/$-->
        <!--$?--><template id="B:1"></template><!--/$--></main>
        <div hidden id="S:0"><p>{Text}</p></div><script>$RC("B:0","S:0")</script>
        <div hidden id="S:1"><p>{Changed}</p></div><script>$RC("B:1","S:1")</script></body>
        """;

    public static ScrapingTestData Create(Faker faker) => new(faker);
}
