using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Demo;

// The jobs of the demo data from the oldest, one for each state and many that just went well
internal static class DemoJobs
{
    public const string PriceMonitor = "Price monitor";

    public const string NewsletterImport = "Newsletter import";

    private const int FirstUsual = 2;

    private const int Usual = 52;

    private static readonly string[] Hosts =
    [
        "shop.example", "docs.example", "blog.example", "news.example", "help.example", "catalog.example",
        "careers.example", "events.example"
    ];

    private static readonly string[] Sections = ["", "products", "guides", "articles", "releases"];

    public static IReadOnlyList<DemoJob> All { get; } =
    [
        Expired(),
        .. Enumerable.Range(FirstUsual, Usual).Select(UsualJob),
        new()
        {
            Number = 54,
            Kind = JobKind.Crawl,
            Status = JobStatus.Failed,
            Address = new Uri("https://private.example/members"),
            MinutesAgo = 520,
            Skipped = 1,
            Error = "robots.txt of private.example does not allow the start page.",
            Key = PriceMonitor
        },
        new()
        {
            Number = 55,
            Kind = JobKind.Batch,
            Status = JobStatus.Cancelled,
            Address = new Uri("https://catalog.example/items/1"),
            MinutesAgo = 410,
            Completed = 58,
            Failed = 2,
            Cancelled = 60,
            Key = NewsletterImport
        },
        new()
        {
            Number = 56,
            Kind = JobKind.Crawl,
            Address = new Uri("https://help.example/"),
            MinutesAgo = 300,
            Completed = 87,
            WithoutActions = 6,
            Failed = 9,
            Skipped = 4,
            Key = PriceMonitor
        },
        new()
        {
            Number = 57,
            Kind = JobKind.Crawl,
            Address = new Uri(
                "https://documentation.platform-engineering.example/reference/api/v2/resources/subscriptions/"
                + "lifecycle-and-renewal-rules?region=eu-central&include=deprecated&sort=updated"),
            MinutesAgo = 190,
            Completed = 23,
            Key = NewsletterImport
        },
        new()
        {
            Number = 58,
            Kind = JobKind.Crawl,
            Address = new Uri("https://archive.example/"),
            MinutesAgo = 120,
            Completed = 2_981,
            Failed = 19,
            Skipped = 42
        },
        new()
        {
            Number = 59,
            Kind = JobKind.Batch,
            Address = new Uri("https://news.example/today/1"),
            MinutesAgo = 45,
            Completed = 17,
            Failed = 1,
            HasWebhook = true,
            Key = PriceMonitor
        },
        new()
        {
            Number = 60,
            Kind = JobKind.Crawl,
            Status = JobStatus.Running,
            Address = new Uri("https://docs.example/"),
            MinutesAgo = 4,
            Completed = 71,
            Failed = 3,
            Open = 54,
            Key = PriceMonitor
        },
        new()
        {
            Number = 61,
            Kind = JobKind.Batch,
            Status = JobStatus.Running,
            Address = new Uri("https://shop.example/offers/1"),
            MinutesAgo = 1,
            Completed = 31,
            Open = 9,
            Key = PriceMonitor
        }
    ];

    private static DemoJob Expired() =>
        new()
        {
            Number = 1,
            Kind = JobKind.Crawl,
            Address = new Uri("https://events.example/2025"),
            MinutesAgo = 9 * 24 * 60,
            Completed = 64,
            IsExpired = true,
            Key = NewsletterImport
        };

    private static DemoJob UsualJob(int number)
    {
        var host = Hosts[number % Hosts.Length];
        var section = Sections[number % Sections.Length];
        var kind = number % 3 == 0 ? JobKind.Batch : JobKind.Crawl;

        return new DemoJob
        {
            Number = number,
            Kind = kind,
            Address = new Uri($"https://{host}/{section}"),
            MinutesAgo = 700 + (Usual + FirstUsual - number) * 130,
            Completed = 5 + number * 7 % 43,
            Failed = number % 11 == 0 ? 2 : 0,
            Key = (number % 4) switch
            {
                0 => null,
                1 => NewsletterImport,
                _ => PriceMonitor
            }
        };
    }
}
