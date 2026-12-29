using System.Globalization;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Jobs.Requests;

/// <summary>
/// The addresses of a batch, sorted into those to scrape and those that cannot be.
/// </summary>
/// <param name="Pages">Each page once, in the order sent.</param>
/// <param name="Invalid">The addresses that cannot be scraped, in the order sent.</param>
public sealed record BatchUrls(IReadOnlyList<JobAddress> Pages, IReadOnlyList<InvalidUrl> Invalid)
{
    // Enough to see what is wrong, and an answer nobody has to scroll through
    private const int MostReported = 50;

    public static BatchUrls Of(IReadOnlyList<string> texts)
    {
        var pages = new List<JobAddress>();
        var invalid = new List<InvalidUrl>();
        var known = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < texts.Count; index++)
        {
            // JSON lets a null into the list
            var text = texts[index] ?? "";

            if (ProblemOf(text, out var url) is { } problem)
            {
                invalid.Add(new InvalidUrl(index, text, problem));
                continue;
            }

            var page = new JobAddress(url, PageKey.Of(url));
            if (known.Add(page.Key)) pages.Add(page);
        }

        return new BatchUrls(pages, invalid);
    }

    public void EnsureValid()
    {
        if (Invalid.Count == 0) return;

        var details = Invalid
            .Take(MostReported)
            .ToDictionary(url => FieldOf(url.Index), url => new[] { url.Problem });
        var error = new CrawlstoneError(ErrorCode.InvalidRequest, $"{Invalid.Count} of the URLs can't be scraped.")
        {
            Details = details
        };

        throw new CrawlstoneException(error);
    }

    // The rules of a single scrape, so a batch takes what the scrape endpoint takes
    private static string? ProblemOf(string text, out Uri url)
    {
        url = null!;
        if (string.IsNullOrWhiteSpace(text) || !Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out var sent))
            return "The URL is not a web address.";

        // Postgres takes none, and one such address would refuse the whole batch
        if (text.Contains('\0')) return "The URL holds a null character.";

        url = TargetUrl.Complete(sent);

        var request = new ScrapeRequest
        {
            Url = url
        };

        try
        {
            ScrapeRequestRules.Check(request);
            return null;
        }
        catch (CrawlstoneException exception)
        {
            return exception.Error.Message;
        }
    }

    private static string FieldOf(int index) => $"urls[{index.ToString(CultureInfo.InvariantCulture)}]";
}
