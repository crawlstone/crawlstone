using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// Rules whose <c>{PropertyName}</c> is the whole key, such as <c>Crawlstone:Fetching:HostDelayMs</c>.
/// </summary>
public abstract class SettingsValidator<TOptions>(string section) : AbstractValidator<TOptions>
{
    protected override void OnRuleAdded(IValidationRule<TOptions> rule) =>
        rule.SetDisplayName($"{section}:{rule.PropertyName?.Replace('.', ':')}");
}
