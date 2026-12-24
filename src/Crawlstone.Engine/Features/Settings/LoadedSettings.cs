namespace Crawlstone.Engine.Features.Settings;

public sealed class LoadedSettings(SettingOverrides stored, ReadableOverrides readable)
{
    public static LoadedSettings None { get; } =
        new(SettingOverrides.None, new ReadableOverrides([], new HashSet<string>()));

    public SettingOverrides Stored { get; } = stored;

    public ReadableOverrides Readable { get; } = readable;
}
