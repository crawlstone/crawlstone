using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>What the dashboard and the tests know about one setting, and how to read and write it.</summary>
public sealed class SettingDefinition
{
    private readonly PropertyInfo _property;

    // The nested options objects on the way to the property, such as SearXng of Search:SearXng:BaseUrl
    private readonly IReadOnlyList<PropertyInfo> _parents;

    private readonly ValidationAttribute[] _rules;

    public SettingDefinition(string path, IReadOnlyList<PropertyInfo> parents, PropertyInfo property)
    {
        var setting = property.GetCustomAttribute<SettingAttribute>()!;
        var range = property.GetCustomAttribute<RangeAttribute>();

        Path = path;
        Label = setting.Label;
        Help = setting.Help;
        Unit = setting.Unit;
        IsSecret = setting.Secret;
        Kind = KindOf(property);
        Minimum = range?.Minimum;
        Maximum = range?.Maximum;
        Choices = property.PropertyType.IsEnum ? Enum.GetNames(property.PropertyType) : [];

        _parents = parents;
        _property = property;
        _rules = [.. property.GetCustomAttributes<ValidationAttribute>()];

        if (IsSecret && Kind != SettingKind.Text)
            throw new InvalidOperationException($"The secret setting {path} must be a string");

        // Neither the configuration nor the dashboard could ever change it
        if (property.GetSetMethod() is null)
            throw new InvalidOperationException($"The setting {path} needs a public setter");
    }

    // The configuration key below `Crawlstone:`, such as Fetching:HostDelayMs
    public string Path { get; }

    public string Label { get; }

    public string Help { get; }

    public string? Unit { get; }

    public bool IsSecret { get; }

    public SettingKind Kind { get; }

    public object? Minimum { get; }

    public object? Maximum { get; }

    public IReadOnlyList<string> Choices { get; }

    /// <summary>The nested options objects on the way to the property, the outermost first.</summary>
    public IEnumerable<object> NestedOf(object options)
    {
        var owner = options;

        foreach (var parent in _parents)
        {
            owner = parent.GetValue(owner)!;
            yield return owner;
        }
    }

    public string Read(object options) => SettingText.Format(ValueOf(options));

    /// <summary>Sets the value the text holds, or returns false and leaves the options alone.</summary>
    public bool TryWrite(object options, string text)
    {
        var value = SettingText.Parse(_property.PropertyType, text);
        if (value is null) return false;

        Write(options, value);

        return true;
    }

    public void Write(object options, object value) => _property.SetValue(OwnerOf(options), value);

    /// <summary>What the property's validation attributes say, naming the setting by its label.</summary>
    public IEnumerable<string> ProblemsOf(object options)
    {
        var owner = OwnerOf(options);
        var context = new ValidationContext(owner)
        {
            DisplayName = Label,
            MemberName = _property.Name
        };

        return _rules
            .Select(rule => (Rule: rule, Result: rule.GetValidationResult(_property.GetValue(owner), context)))
            .Where(checkedRule => checkedRule.Result != ValidationResult.Success)
            .Select(broken => WordsOf(broken.Rule) ?? broken.Result!.ErrorMessage ?? NotAccepted);
    }

    // The framework's own words are for whoever writes the code: "The field X must be ..."
    private string? WordsOf(ValidationAttribute rule) =>
        rule switch
        {
            { ErrorMessage: not null } => null,
            RangeAttribute range => string.Create(
                CultureInfo.InvariantCulture, $"{Label} must be between {range.Minimum} and {range.Maximum}."),
            StringLengthAttribute length => $"{Label} takes {length.MaximumLength} characters at most.",
            RequiredAttribute => $"{Label} can't be empty.",
            _ => null
        };

    public string NotAccepted =>
        Kind switch
        {
            SettingKind.Switch => $"{Label} must be true or false.",
            SettingKind.WholeNumber => $"{Label} must be a whole number.",
            SettingKind.Number => $"{Label} must be a number.",
            SettingKind.Choice => $"{Label} must be one of {string.Join(", ", Choices)}.",
            _ => $"{Label} holds a character that cannot be stored."
        };

    private object? ValueOf(object options) => _property.GetValue(OwnerOf(options));

    private object OwnerOf(object options) => _parents.Aggregate(options, (owner, parent) => parent.GetValue(owner)!);

    private static SettingKind KindOf(PropertyInfo property)
    {
        var type = property.PropertyType;
        if (type == typeof(bool)) return SettingKind.Switch;
        if (type == typeof(int)) return SettingKind.WholeNumber;
        if (type == typeof(double)) return SettingKind.Number;
        if (type == typeof(string)) return SettingKind.Text;
        if (type == typeof(string[])) return SettingKind.List;
        if (type.IsEnum) return SettingKind.Choice;

        throw new InvalidOperationException($"{property.DeclaringType}.{property.Name} has no type a setting can have");
    }
}
