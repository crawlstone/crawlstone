using Bogus;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Tests.Components.Playground.Support;

public class PlaygroundTestData(Faker faker) : ITestData<PlaygroundTestData>
{
    private static readonly string[] Titles = ["Lärchenbretter nach Maß", "Almsommer im Lungau", "Honig vom Attersee"];

    public string Address { get; } = $"https://shop-{faker.Random.AlphaNumeric(6)}.example/preise";

    public string Title { get; } = faker.PickRandom(Titles);

    public string Text { get; } = $"Lagerstand {faker.Random.AlphaNumeric(8)}";

    public string Secret { get; } = $"geheim-{faker.Random.AlphaNumeric(12)}";

    public string Query { get; } = $"Holz {faker.Random.AlphaNumeric(6)}";

    public ScrapeResult Result =>
        new()
        {
            Id = new Guid(1, 0, 0, new byte[8]),
            Url = new Uri(Address),
            FinalUrl = new Uri(Address),
            StatusCode = 200,
            Markdown = $"# {Title}\n\n{Text}",
            Metadata = new PageMetadata
            {
                Title = Title
            },
            Fetch = Fetched(new FetchAttempt(FetchRung.Http, AttemptOutcome.Ok, null, 200, TimeSpan.FromSeconds(1)))
        };

    public WebHit Hit => new(1, Address, Title, Text);

    public static FetchInfo Fetched(params FetchAttempt[] attempts) =>
        new(attempts[^1].Rung, CacheStatus.Miss, null, TimeSpan.FromMilliseconds(1_200), attempts);

    public static PlaygroundTestData Create(Faker faker) => new(faker);
}
