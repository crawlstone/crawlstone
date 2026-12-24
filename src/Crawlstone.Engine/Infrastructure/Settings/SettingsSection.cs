using System.Reflection;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>A `[RuntimeSettings]` class as the settings page shows it, its settings in declaration order.</summary>
public sealed record SettingsSection(string Name, string Title, int Order, IReadOnlyList<SettingDefinition> Settings)
{
    public static SettingsSection Of(Type type)
    {
        var attribute = type.GetCustomAttribute<RuntimeSettingsAttribute>()
            ?? throw new InvalidOperationException($"{type} has no [RuntimeSettings]");

        return new(
            Name: attribute.Section,
            Title: attribute.Title ?? attribute.Section,
            Order: attribute.Order,
            Settings: [.. SettingsOf(type, attribute.Section, [])]);
    }

    public SettingDefinition? Find(string path) =>
        Settings.FirstOrDefault(setting => setting.Path == path);

    // A property without [Setting] that holds options of its own adds its name to their paths
    private static IEnumerable<SettingDefinition> SettingsOf(
        Type type, string path, IReadOnlyList<PropertyInfo> parents) =>
        type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .OrderBy(property => property.MetadataToken)
            .SelectMany(property =>
                property.IsDefined(typeof(SettingAttribute))
                    ? [new SettingDefinition($"{path}:{property.Name}", parents, property)]
                    : NestedSettingsOf(property, path, parents));

    private static IEnumerable<SettingDefinition> NestedSettingsOf(
        PropertyInfo property, string path, IReadOnlyList<PropertyInfo> parents) =>
        property.PropertyType is { IsClass: true } type && type.Assembly == property.DeclaringType!.Assembly
            ? SettingsOf(type, $"{path}:{property.Name}", [.. parents, property])
            : [];
}
