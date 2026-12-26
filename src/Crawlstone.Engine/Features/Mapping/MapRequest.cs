using System.Text.Json.Serialization;
using FluentValidation;

namespace Crawlstone.Engine.Features.Mapping;

/// <summary>
/// What a map request asks for: the pages of the site at an address.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MapRequest
{
    /// <summary>
    /// Address of the site to map.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// Words that put the pages that fit them first; no page is left out, <c>null</c> keeps the order found.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Whether the sitemaps of the site are read besides its other sources, not at all, or alone.
    /// </summary>
    public SitemapMode Sitemap { get; init; }

    /// <summary>
    /// Whether pages on subdomains of the site count.
    /// </summary>
    public bool IncludeSubdomains { get; init; } = true;

    /// <summary>
    /// Whether the query is dropped from each address, so pages that differ only there count once.
    /// </summary>
    public bool IgnoreQueryParameters { get; init; } = true;

    /// <summary>
    /// The most pages to return.
    /// </summary>
    public int Limit { get; init; } = 5_000;

    /// <summary>
    /// Time for the whole map, in milliseconds; what is found by then is returned.
    /// </summary>
    public int TimeoutMs { get; init; } = 60_000;

    /// <summary>
    /// Whether cached sitemaps, a cached start page and lately scraped pages count.
    /// </summary>
    public bool UseCache { get; init; } = true;
}

/// <summary>
/// The rules of a map's fields; <see cref="MapRequestRules"/> checks the address first.
/// </summary>
public sealed class MapRequestValidator : AbstractValidator<MapRequest>
{
    private const int MaxSearchLength = 500;

    private const int MinTimeoutMs = 1_000;

    private const int MaxTimeoutMs = 300_000;

    // The refusal names the fields in this order
    public MapRequestValidator()
    {
        RuleFor(request => request.Limit)
            .InclusiveBetween(1, MapRequestRules.MaxLimit)
            .WithMessage($"The limit must be between 1 and {MapRequestRules.MaxLimit}.");

        RuleFor(request => request.Search)
            .MaximumLength(MaxSearchLength)
            .WithMessage($"The search can have up to {MaxSearchLength} characters.");

        RuleFor(request => request.Sitemap)
            .IsInEnum()
            .WithMessage("The sitemap is include, skip or only.");

        RuleFor(request => request.TimeoutMs)
            .InclusiveBetween(MinTimeoutMs, MaxTimeoutMs)
            .WithMessage("The timeout must be between {From} and {To} milliseconds.");
    }
}
