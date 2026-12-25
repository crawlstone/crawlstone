using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Features.Searching;

public sealed class SearchOptionsValidator : SettingsValidator<SearchOptions>
{
    public SearchOptionsValidator() : base(SearchOptions.Section)
    {
        // An unknown name is missing from the order that is found, and one entered twice stands there once
        RuleFor(options => options.Order)
            .Must((options, names) => names.Length == 0 || options.FindOrder().Count == names.Length)
            .WithMessage("{PropertyName} takes SearXng, Brave and Serper, each at most once.");

        RuleFor(options => options.ScrapeConcurrency).Between(1, 50);
        RuleFor(options => options.CooldownSeconds).Between(0, 86_400);
        RuleFor(options => options.SearXng.BaseUrl)
            .Must(IsEmptyOrBaseAddress)
            .WithMessage("{PropertyName} must be an http or https URL without a password or a query.");

        RuleFor(options => options.Brave.ApiKey).HeaderKey();
        RuleFor(options => options.Serper.ApiKey).HeaderKey();
    }

    private static bool IsEmptyOrBaseAddress(string text) =>
        text.Length == 0
        || (Uri.TryCreate(text, UriKind.Absolute, out var url)
            && url is { Scheme: "http" or "https", UserInfo: "", Query: "", Fragment: "" });
}
