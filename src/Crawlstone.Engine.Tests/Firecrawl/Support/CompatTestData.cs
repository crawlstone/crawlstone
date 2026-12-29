using Bogus;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Tests.Firecrawl.Support;

public class CompatTestData(Faker faker) : ITestData<CompatTestData>
{
    public string Token { get; } = faker.Random.AlphaNumeric(24);

    // A page that says as much about itself as a page can, and more than it should
    public string PageWithMetadata { get; } =
        """
        <html lang="de"><head>
          <title>Zirbenholz</title>
          <meta name="description" content="Möbel aus Zirbe">
          <meta name="keywords" content="zirbe, holz">
          <meta name="robots" content="index">
          <meta name="theme-color" content="#fff">
          <meta name="rating" content="a"><meta name="rating" content="b">
          <meta name="error" content="forged">
          <meta name="statusCode" content="999">
          <meta property="og:title" content="Zirbe">
          <meta property="og:description" content="Aus den Alpen">
          <meta property="og:image" content="/zirbe.png">
          <meta property="og:site_name" content="Tischlerei">
          <meta name="twitter:card" content="summary">
          <meta property="og:locale" content="de_AT">
          <meta property="og:locale:alternate" content="de_DE">
          <meta property="og:locale:alternate" content="fr_FR">
          <meta property="article:published_time" content="2026-01-02">
          <meta property="article:modified_time" content="2026-01-03">
          <meta property="article:tag" content="holz"><meta property="article:tag" content="alpen">
          <meta name="DC.date" content="2026">
          <link rel="icon" href="/zirbe.ico">
          <link rel="alternate" hreflang="fr" href="/fr">
          <script type="application/ld+json">{ "@type": "Product" }</script>
        </head><body><main><h1>Preisliste</h1><p>Preise auf Anfrage</p></main></body></html>
        """;

    public ScrapeResult Result { get; } =
        new()
        {
            Id = faker.Random.Guid(),
            Url = new Uri("https://shop.example/a"),
            FinalUrl = new Uri("https://shop.example/b"),
            StatusCode = 200,
            Metadata = new PageMetadata(),
            Fetch = new FetchInfo(FetchRung.Http, CacheStatus.Miss, null, TimeSpan.Zero, [])
        };

    public static CompatTestData Create(Faker faker) => new(faker);
}
