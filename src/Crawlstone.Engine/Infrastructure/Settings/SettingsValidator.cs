using System.Reflection;
using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>The rules of a `[RuntimeSettings]` class, whose messages name a setting by its label.</summary>
public abstract class SettingsValidator<TOptions> : AbstractValidator<TOptions>
{
    protected override void OnRuleAdded(IValidationRule<TOptions> rule)
    {
        var setting = rule.Member?.GetCustomAttribute<SettingAttribute>();
        if (setting is not null) rule.SetDisplayName(setting.Label);
    }
}
