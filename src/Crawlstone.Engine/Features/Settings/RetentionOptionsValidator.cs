using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

public sealed class RetentionOptionsValidator : SettingsValidator<RetentionOptions>
{
    public RetentionOptionsValidator() : base(RetentionOptions.Section)
    {
        RuleFor(options => options.RequestLogDays).Between(1, 3650);
        RuleFor(options => options.FileHours).Between(1, 8760);
        RuleFor(options => options.AuditDays).Between(0, 36_500);
    }
}
