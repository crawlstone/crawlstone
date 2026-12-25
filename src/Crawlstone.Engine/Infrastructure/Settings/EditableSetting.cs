namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>A text setting the dashboard edits. A secret is stored encrypted and never shown again.</summary>
public sealed record EditableSetting(string Name, string Label, string Help, bool IsSecret = false);
