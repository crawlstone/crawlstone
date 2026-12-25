using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

public sealed class BrowserSettingsValidator : SettingsValidator<BrowserSettings>
{
    public BrowserSettingsValidator() : base(BrowserSettings.Section)
    {
        RuleFor(settings => settings.MaxPages).Between(1, 32);
        RuleFor(settings => settings.RecycleAfterPages).Between(1, 10_000);
        RuleFor(settings => settings.SettleMs).Between(50, 10_000);
        RuleFor(settings => settings.MaxSettleMs).Between(50, 60_000);
        RuleFor(settings => settings.ActionTimeoutSeconds).Between(1, 30);
    }
}
