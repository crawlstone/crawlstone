namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// Marks an options class whose settings an administrator changes in the dashboard. It binds to `Crawlstone:{section}`
/// and needs no registration: consumers take `IOptionsMonitor&lt;T&gt;`.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RuntimeSettingsAttribute(string section) : Attribute
{
    public string Section { get; } = section;

    // The dashboard's name of the section where the key reads badly, such as LLM for Llm
    public string? Title { get; init; }

    // The section's place on the settings page
    public int Order { get; init; }
}
