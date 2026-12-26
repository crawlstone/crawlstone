namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// A text setting the dashboard edits.
/// </summary>
/// <param name="Name">The name of the property in the options class.</param>
/// <param name="Label">What the dashboard calls it.</param>
/// <param name="Help">What the dashboard says about it.</param>
/// <param name="IsSecret">Whether it is stored encrypted and never shown again.</param>
public sealed record EditableSetting(string Name, string Label, string Help, bool IsSecret = false);
