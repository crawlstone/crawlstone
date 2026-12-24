namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// A section's options with the overrides it accepts. `Refused` says for each other one why; `Problems` are what is
/// wrong with the options even so, which only the bootstrap settings can cause.
/// </summary>
public sealed class SectionComposition(
    object options, IReadOnlyList<SettingOverride> accepted,
    IReadOnlyDictionary<string, IReadOnlyList<string>> refused, IReadOnlyList<string> problems)
{
    public object Options { get; } = options;

    public IReadOnlyList<SettingOverride> Accepted { get; } = accepted;

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Refused { get; } = refused;

    public IReadOnlyList<string> Problems { get; } = problems;
}
