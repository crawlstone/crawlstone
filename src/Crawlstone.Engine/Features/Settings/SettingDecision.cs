namespace Crawlstone.Engine.Features.Settings;

/// <summary>What a change comes to: the event to append, or none, or why it is refused.</summary>
public sealed record SettingDecision(object? Change, IReadOnlyList<string> Problems)
{
    public static SettingDecision Nothing { get; } = new(null, []);

    public static SettingDecision Append(object change) => new(change, []);

    public static SettingDecision Refuse(IReadOnlyList<string> problems) => new(null, problems);
}
