using System.Globalization;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// The one text form of a setting's value, in events, audit entries and controls: invariant numbers, `true` and
/// `false`, a choice by its name, a list one item per line.
/// </summary>
public static class SettingText
{
    private const char ItemSeparator = '\n';

    public static string Format(object? value) =>
        value switch
        {
            null => "",
            bool flag => flag ? "true" : "false",
            string[] items => string.Join(ItemSeparator, items),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };

    // Null when the text is no value of the type
    public static object? Parse(Type type, string text)
    {
        // Postgres stores no null character in jsonb
        if (text.Contains('\0')) return null;

        var trimmed = text.Trim();
        if (type == typeof(string)) return trimmed;
        if (type == typeof(string[])) return ItemsOf(trimmed);
        if (type == typeof(bool)) return bool.TryParse(trimmed, out var flag) ? flag : null;
        if (type == typeof(int)) return WholeNumberOf(trimmed);

        return type == typeof(double)
            ? NumberOf(trimmed)
            : ChoiceOf(type, trimmed);
    }

    private static string[] ItemsOf(string text) =>
        text.Split(ItemSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static object? WholeNumberOf(string text) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    private static object? NumberOf(string text)
    {
        const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        var isNumber = double.TryParse(text, styles, CultureInfo.InvariantCulture, out var number);

        return isNumber && double.IsFinite(number)
            ? number
            : null;
    }

    // By name alone, since Enum.Parse also takes numbers no member has
    private static object? ChoiceOf(Type type, string text)
    {
        var name = Enum
            .GetNames(type)
            .FirstOrDefault(name => string.Equals(name, text, StringComparison.OrdinalIgnoreCase));

        return name is null
            ? null
            : Enum.Parse(type, name);
    }
}
