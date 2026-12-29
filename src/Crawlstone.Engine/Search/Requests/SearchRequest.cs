using System.Text.Json.Serialization;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Pipeline;
using FluentValidation;

namespace Crawlstone.Engine.Search.Requests;

/// <summary>
/// A web search.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchRequest
{
    /// <summary>
    /// The words to search for.
    /// </summary>
    public required string Query { get; init; }

    /// <summary>
    /// The most hits of each source.
    /// </summary>
    public int Limit { get; init; } = 10;

    /// <summary>
    /// The kinds of hits to search for, web alone by default.
    /// </summary>
    public IReadOnlyList<SearchSource> Sources { get; init; } = [SearchSource.Web];

    /// <summary>
    /// The time the hits are narrowed to, <c>null</c> for any.
    /// </summary>
    public TimeRange? TimeRange { get; init; }

    /// <summary>
    /// The two-letter code of the country to search in, such as <c>at</c>, <c>null</c> for none.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>
    /// The language to search in, such as <c>de</c> or <c>de-AT</c>, <c>null</c> for none.
    /// </summary>
    public string? Language { get; init; }

    // A place in words, as `Vienna,Austria`. Only `/v2` has it: JSON shows and takes no internal member
    internal string? Location { get; init; }

    /// <summary>
    /// Only hits on these domains or their subdomains are returned.
    /// Empty for all domains.
    /// </summary>
    public IReadOnlyList<string> IncludeDomains { get; init; } = [];

    /// <summary>
    /// Hits on these domains or their subdomains are left out.
    /// </summary>
    public IReadOnlyList<string> ExcludeDomains { get; init; } = [];

    /// <summary>
    /// Whether adult results are filtered strictly.
    /// Brave filters some even without it, and Serper promises nothing.
    /// </summary>
    public bool SafeSearch { get; init; }

    /// <summary>
    /// The time for the whole search with its scrapes, in milliseconds.
    /// </summary>
    public int TimeoutMs { get; init; } = 60_000;

    /// <summary>
    /// How every hit is scraped, <c>null</c> to return the hits alone.
    /// </summary>
    public ScrapeOptions? Scrape { get; init; }
}

/// <summary>
/// The rules of a search's fields, its query and location already trimmed as <see cref="SearchRequestRules"/> does.
/// </summary>
public sealed class SearchRequestValidator : AbstractValidator<SearchRequest>
{
    private const int MaxQueryLength = 500;

    private const int MaxLocationLength = 200;

    private const int MaxLimit = 100;

    private const int MaxIncluded = 20;

    private const int MaxExcluded = 500;

    private const int MinTimeoutMs = 1_000;

    private const int MaxTimeoutMs = 300_000;

    private static readonly HashSet<string> Credentials =
        new(["Authorization", "Cookie", "Proxy-Authorization"], StringComparer.OrdinalIgnoreCase);

    // The refusal names the fields in this order
    public SearchRequestValidator()
    {
        RuleFor(request => request.Query)
            .Length(1, MaxQueryLength)
            .WithMessage($"The query needs 1 to {MaxQueryLength} characters.");

        RuleFor(request => request.Limit)
            .InclusiveBetween(1, MaxLimit)
            .WithMessage($"The limit must be between 1 and {MaxLimit}.");

        RuleFor(request => request.Sources)
            .Must(sources => sources.Count > 0 && sources.All(Enum.IsDefined))
            .WithMessage("Name at least one source: web, news or images.");

        RuleFor(request => request.TimeRange)
            .Must(IsTimeRange)
            .WithMessage("A time range is day, week, month, year, or `from` and `to` with `from` first.");

        RuleFor(request => request.Country)
            .Must(SearchRequestRules.IsCountry)
            .WithMessage("The country must be a two-letter code, such as `at`.");

        RuleFor(request => request.Language)
            .Must(SearchRequestRules.IsLanguage)
            .WithMessage("The language must be a code such as `de` or `de-AT`.");

        RuleFor(request => request.Location)
            .MaximumLength(MaxLocationLength)
            .WithMessage($"The location can have up to {MaxLocationLength} characters.");

        RuleFor(request => request.IncludeDomains).HasNoProblem(domains => ProblemOf(domains, MaxIncluded));
        RuleFor(request => request.ExcludeDomains).HasNoProblem(domains => ProblemOf(domains, MaxExcluded));

        RuleFor(request => request.TimeoutMs)
            .InclusiveBetween(MinTimeoutMs, MaxTimeoutMs)
            .WithMessage("The timeout must be between {From} and {To} milliseconds.");

        // A form of one site is none of the next, and nobody chose the sites a search finds
        RuleFor(request => request.Scrape)
            .Must(scrape => scrape?.Browser is not { Actions.Count: > 0 })
            .OverridePropertyName("scrape.browser.actions")
            .WithMessage("A search takes no actions: they would run on every site it finds.");

        // For the same reason: a password would go to whatever sites the search finds. Never quotes a value
        RuleFor(request => request.Scrape)
            .Must(HasNoCredentials)
            .OverridePropertyName("scrape.request.headers")
            .WithMessage(
                "A search takes no `Authorization`, `Cookie` or `Proxy-Authorization`: "
                + "they would go to every site it finds.");
    }

    private static bool IsTimeRange(TimeRange? range) =>
        range switch
        {
            null or { Preset: not null } => true,
            { From: { } from, To: { } to } => from <= to,
            _ => false
        };

    private static string? ProblemOf(IReadOnlyList<string> domains, int most)
    {
        if (domains.Count > most) return $"There can be up to {most} domains.";

        return domains.All(domain => Domains.HostOf(domain) is not null)
            ? null
            : "A domain is a host name such as `example.org`, without a scheme or a path.";
    }

    private static bool HasNoCredentials(ScrapeOptions? scrape) =>
        scrape is not { Request.Headers: { } headers } || !headers.Keys.Any(Credentials.Contains);
}
