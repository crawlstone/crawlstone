using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Scraping.Caching;

public sealed class PageCacheOptionsValidator : SettingsValidator<PageCacheOptions>
{
    public PageCacheOptionsValidator() : base(PageCacheOptions.Section)
    {
        RuleFor(options => options.DefaultMaxAgeHours).Between(0, 8_760);
        RuleFor(options => options.MaxAgeDays).Between(1, 365);
        RuleFor(options => options.RetentionDays).Between(1, 365);
    }
}
