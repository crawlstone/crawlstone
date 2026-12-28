using System.ComponentModel;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Configuration;

namespace Crawlstone.Engine.Infrastructure.Settings;

public sealed class SectionOptions<TOptions>(EditableSection section, IValidator<TOptions> validator) : ISectionOptions
    where TOptions : class, new()
{
    public EditableSection Section => section;

    public SettingKind KindOf(EditableSetting setting)
    {
        if (setting.IsSecret) return SettingKind.Secret;

        var type = TypeOf(setting);
        if (type.IsEnum) return SettingKind.Choice;
        if (type == typeof(bool)) return SettingKind.Switch;
        if (type == typeof(string)) return SettingKind.Text;
        if (type == typeof(int) || type == typeof(double)) return SettingKind.Number;

        throw new InvalidOperationException($"The dashboard can't edit {typeof(TOptions)}.{setting.Name}, a {type}");
    }

    public string DefaultOf(EditableSetting setting)
    {
        var value = PropertyOf(setting).GetValue(new TOptions());
        return TextOf(value);
    }

    public string? Normalize(EditableSetting setting, string text)
    {
        var type = TypeOf(setting);

        try
        {
            // What the binder reads the configuration with
            var value = TypeDescriptor.GetConverter(type).ConvertFromInvariantString(text);
            var isKnown = !type.IsEnum || (value is not null && Enum.IsDefined(type, value));

            return isKnown
                ? TextOf(value)
                : null;
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or OverflowException)
        {
            return null;
        }
    }

    public IReadOnlyList<ValidationFailure> Check(IReadOnlyDictionary<string, string?> values)
    {
        // The binder would throw at them
        var unreadable = section.Settings
            .Select(setting => (Setting: setting, Text: values.GetValueOrDefault(section.PathOf(setting))))
            .Where(entry => entry.Text is not null && Normalize(entry.Setting, entry.Text) is null)
            .Select(entry => FailureOf(entry.Setting, entry.Text!))
            .ToList();

        if (unreadable.Count > 0) return unreadable;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var options = configuration
            .GetSection(section.Key)
            .Get<TOptions>() ?? new TOptions();

        return validator.Validate(options).Errors;
    }

    private ValidationFailure FailureOf(EditableSetting setting, string text)
    {
        var problem = KindOf(setting) switch
        {
            SettingKind.Switch => "must be true or false",
            SettingKind.Choice => $"must be one of {string.Join(", ", Enum.GetNames(TypeOf(setting)))}",
            _ when BigInteger.TryParse(text, out _) => "is too large",
            _ when TypeOf(setting) == typeof(int) => "must be a whole number",
            _ => "must be a number, with a point before the decimals"
        };

        return new ValidationFailure(setting.Name, $"{section.PathOf(setting)} {problem}.");
    }

    private static string TextOf(object? value) =>
        value switch
        {
            true => "true",
            false => "false",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
        };

    private static Type TypeOf(EditableSetting setting) => PropertyOf(setting).PropertyType;

    private static PropertyInfo PropertyOf(EditableSetting setting) =>
        typeof(TOptions).GetProperty(setting.Name)
        ?? throw new InvalidOperationException($"{typeof(TOptions)} has no property {setting.Name}");
}
