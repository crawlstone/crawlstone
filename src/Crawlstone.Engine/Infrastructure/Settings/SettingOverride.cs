namespace Crawlstone.Engine.Infrastructure.Settings;

// No record, since a record prints its members and the text may be a secret
public sealed class SettingOverride(string path, string text)
{
    public string Path { get; } = path;

    public string Text { get; } = text;
}
