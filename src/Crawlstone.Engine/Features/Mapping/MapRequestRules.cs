using System.Globalization;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Scraping.Requests;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Mapping;

/// <summary>What a map may ask for; the refusal names every field that breaks a rule.</summary>
internal static class MapRequestRules
{
    public const int MaxLimit = 100_000;

    private const int MaxSearchLength = 500;

    private const int MinTimeoutMs = 1_000;

    private const int MaxTimeoutMs = 300_000;

    public static void Check(MapRequest request)
    {
        var page = new ScrapeRequest
        {
            Url = request.Url
        };

        ScrapeRequestRules.Check(page);

        Refuse(
            ("limit", ProblemOfLimit(request.Limit)),
            ("search", ProblemOfSearch(request.Search)),
            ("sitemap", Enum.IsDefined(request.Sitemap) ? null : "The sitemap is include, skip or only."),
            ("timeoutMs", ProblemOfTimeout(request.TimeoutMs))
        );
    }

    private static void Refuse(params (string Field, string? Problem)[] checks)
    {
        var broken = checks
            .Where(check => check.Problem is not null)
            .ToDictionary(check => check.Field, check => new[] { check.Problem! });
        if (broken.Count == 0) return;

        var error = new CrawlstoneError(ErrorCode.InvalidRequest, broken.Values.First()[0])
        {
            Details = broken
        };

        throw new CrawlstoneException(error);
    }

    private static string? ProblemOfLimit(int limit) =>
        limit is < 1 or > MaxLimit
            ? $"The limit must be between 1 and {MaxLimit}."
            : null;

    private static string? ProblemOfSearch(string? search) =>
        search?.Length > MaxSearchLength
            ? $"The search can have up to {MaxSearchLength} characters."
            : null;

    private static string? ProblemOfTimeout(int milliseconds) =>
        milliseconds is < MinTimeoutMs or > MaxTimeoutMs
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"The timeout must be between {MinTimeoutMs} and {MaxTimeoutMs} milliseconds.")
            : null;
}
