using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Search.Options;

public sealed class SearchOptionsValidator : SettingsValidator<SearchOptions>
{
    public SearchOptionsValidator() : base(SearchOptions.Section)
    {
        // An unknown name is missing from the order that is found, and one entered twice stands there once
        RuleFor(options => options.Order)
            .Must((options, names) => names.Length == 0 || options.FindOrder().Count == names.Length)
            .WithMessage("{PropertyName} takes SearXng, Brave, Serper and Litescrape, each at most once.");

        RuleFor(options => options.ScrapeConcurrency).Between(1, 50);
        RuleFor(options => options.MaxPaidCalls).Between(1, 15);
        RuleFor(options => options.CooldownSeconds).Between(0, 86_400);
    }
}
