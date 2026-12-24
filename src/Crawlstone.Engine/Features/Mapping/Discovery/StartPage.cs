using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Mapping.Discovery;

/// <summary>The page at the address of a map: as it came, or why it did not.</summary>
internal sealed record StartPage(ScrapeResult? Result, CrawlstoneError? Failure)
{
    public static StartPage None { get; } = new(null, null);

    /// <summary>An error page may link anywhere.</summary>
    public bool HasLinks => Result is { StatusCode: < 400 };

    public string? Warning =>
        (Result, Failure) switch
        {
            (_, { } failure) => $"The start page could not be read. {failure.Message}",
            ({ StatusCode: >= 400 and var status }, _) => $"The start page answered with the status {status}.",
            _ => null
        };
}
