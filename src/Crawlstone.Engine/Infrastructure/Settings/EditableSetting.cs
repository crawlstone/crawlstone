namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// A setting the dashboard edits. The type of its property decides how, see <see cref="SettingKind"/>.
/// </summary>
/// <param name="Name">The name of the property in the options class.</param>
/// <param name="Label">What the dashboard calls it.</param>
/// <param name="Help">What the dashboard says about it.</param>
/// <param name="IsSecret">Whether it is stored encrypted and never shown again.</param>
public sealed record EditableSetting(string Name, string Label, string Help, bool IsSecret = false)
{
    /// <summary>
    /// What a number counts, such as <c>ms</c>, <c>null</c> when the label says it.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    /// The values of an enum in the order they are offered, empty for every other type.
    /// </summary>
    public IReadOnlyList<SettingChoice> Choices { get; init; } = [];

    /// <summary>
    /// The name of the setting with the address a secret is sent to, <c>null</c> when that is fixed. A new address
    /// takes the secret only when it is entered along with it.
    /// </summary>
    public string? SentTo { get; init; }

    /// <summary>
    /// A value as a person reads it, with its unit or under the label of its choice.
    /// </summary>
    public string InWords(string value)
    {
        if (Unit is not null) return $"{value} {Unit}";

        return Choices.FirstOrDefault(choice => choice.Value == value)?.Label ?? value;
    }
}
