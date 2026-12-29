using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using FluentValidation;

namespace Crawlstone.Engine.Scrape.Requests;

/// <summary>
/// One page to scrape; only the URL has no default.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrapeRequest : ScrapeOptions
{
    /// <summary>
    /// The address of the page.
    /// </summary>
    public required Uri Url { get; init; }

    // Read in place of a page, so nothing is fetched. Internal, or a caller of the API could send one in JSON
    internal UploadedFile? File { get; init; }
}

/// <summary>
/// The rules of a request's fields; <see cref="ScrapeRequestRules"/> refuses an address that is no web address first.
/// </summary>
public sealed class ScrapeRequestValidator : AbstractValidator<ScrapeRequest>
{
    private const int MaxUrlLength = 4_096;

    private const int MinTimeoutMs = 1_000;

    private const int MaxTimeoutMs = 300_000;

    private const int MaxWaitMs = 60_000;

    private const int MaxLanguages = 10;

    // The refusal names the fields in this order
    public ScrapeRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Url)
            .Must(url => url is { IsAbsoluteUri: true, HasReadableHost: true })
            .WithMessage("The URL is not a web address.")
            .Must(url => url.AbsoluteUri.Length <= MaxUrlLength)
            .WithMessage($"The URL can have up to {MaxUrlLength} characters.")
            .Must(url => url.UserInfo.Length == 0)
            .WithMessage("The URL can't hold a user name or password. Send an Authorization header.");

        RuleFor(request => request.Formats).Formats();
        RuleFor(request => request.Content.Include).Selectors();
        RuleFor(request => request.Content.Exclude).Selectors();

        RuleFor(request => request.Browser.Mode)
            .NotEqual(BrowserMode.Never)
            .When(NeedsBrowser)
            .WithMessage("Waits, actions, screenshots, viewport and dark mode need a browser, not `never`.");

        RuleFor(request => request.Browser.WaitForMs)
            .GreaterThanOrEqualTo(0)
            .WithMessage("The wait can't be negative.")
            .LessThanOrEqualTo(MaxWaitMs)
            .WithMessage($"The wait can take up to {MaxWaitMs / 1_000} seconds.");

        RuleFor(request => request.Browser.WaitForSelector).HasNoProblem(SelectorRules.ProblemOf);

        RuleFor(request => request.Browser.Viewport)
            .HasNoProblem(viewport => FormatRules.ProblemOf(quality: null, viewport));

        RuleFor(request => request.Browser.Actions)
            .HasNoProblem(ActionRules.ProblemOf)
            .Must((request, _) => request.Browser.WaitForMs > MaxWaitMs || WaitOf(request.Browser) <= MaxWaitMs)
            .WithMessage($"All waits together, `waitForMs` included, can take up to {MaxWaitMs / 1_000} seconds.");

        RuleFor(request => request.Request.Headers).HasNoProblem(HeaderRules.ProblemOf);

        RuleFor(request => request.Request.TimeoutMs)
            .InclusiveBetween(MinTimeoutMs, MaxTimeoutMs)
            .WithMessage("The timeout must be between {From} and {To} milliseconds.");

        RuleFor(request => request.Request.Country)
            .Must(LocaleRules.IsCountry)
            .WithMessage("The country must be a two-letter code, such as `at`.");

        RuleFor(request => request.Request.Languages)
            .Must(languages => languages.Count <= MaxLanguages)
            .WithMessage($"There can be up to {MaxLanguages} languages.")
            .Must(languages => languages.All(LocaleRules.IsLanguage))
            .WithMessage("A language must be a tag such as `de` or `de-AT`.");

        RuleFor(request => request.Cache.MaxAgeMs)
            .GreaterThanOrEqualTo(0)
            .WithMessage("An age can't be negative.");

        RuleFor(request => request.Cache.MinAgeMs)
            .GreaterThanOrEqualTo(0)
            .WithMessage("An age can't be negative.");

        RuleFor(request => request.Documents.MaxPages)
            .GreaterThanOrEqualTo(1)
            .WithMessage("At least one page must be read.");
    }

    private static bool NeedsBrowser(ScrapeRequest request) =>
        request.Browser.WaitForMs > 0
        || request.Browser.WaitForSelector is not null
        || request.Browser.Viewport is not null
        || request.Browser.ColorScheme is PageColors.Dark
        || request.Browser.Actions.Count > 0
        || request.Formats.OfType<ScreenshotFormat>().Any();

    private static long WaitOf(BrowserOptions browser) =>
        browser.WaitForMs + browser.Actions
            .OfType<WaitAction>()
            .Sum(wait => (long)(wait.Milliseconds ?? 0));
}
