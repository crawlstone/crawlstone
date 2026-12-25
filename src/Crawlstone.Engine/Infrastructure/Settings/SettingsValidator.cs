using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>Rules whose `{PropertyName}` is the whole key, such as Crawlstone:Fetching:HostDelayMs.</summary>
public abstract class SettingsValidator<TOptions>(string section) : AbstractValidator<TOptions>
{
    protected override void OnRuleAdded(IValidationRule<TOptions> rule) =>
        rule.SetDisplayName($"{section}:{rule.PropertyName?.Replace('.', ':')}");
}
