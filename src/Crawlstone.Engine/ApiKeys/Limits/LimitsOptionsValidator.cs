using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.ApiKeys.Limits;

public sealed class LimitsOptionsValidator : SettingsValidator<LimitsOptions>
{
    public LimitsOptionsValidator() : base(LimitsOptions.Section)
    {
        RuleFor(options => options.RequestsPerMinute).Between(1, ApiKeyRules.MaxRequestsPerMinute);
        RuleFor(options => options.StatusRequestsPerMinute).Between(1, ApiKeyRules.MaxRequestsPerMinute);
        RuleFor(options => options.ConcurrentScrapes).Between(1, 1_000);
        RuleFor(options => options.QueuedScrapes).Between(0, 100_000);
    }
}
