using System.Globalization;
using System.Text.Json;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Notes which Chromes run, so the next start ends those a killed Flint left behind and removes their profiles. A
/// note that can't be written costs that only, never a page.
/// </summary>
internal partial class ChromeRecords(string folder, ILogger<ChromeRecords> logger)
{
    private const string ProfilePrefix = "playwright_chromiumdev_profile-";

    public static string DefaultFolder => Path.Combine(Path.GetTempPath(), "flint-chrome");

    public virtual void Add(ProcessIdentity chrome, string? profile)
    {
        var record = new ChromeRecord(chrome, ProcessIdentity.Current, profile);

        TryFiles(() =>
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(PathOf(chrome), JsonSerializer.Serialize(record));
        });
    }

    /// <summary>Forgets a Chrome that ended, with the profile a killed one leaves.</summary>
    public void Remove(ProcessIdentity chrome, string? profile) =>
        TryFiles(() =>
        {
            File.Delete(PathOf(chrome));
            RemoveProfile(profile);
        });

    /// <summary>Ends each Chrome whose Flint is gone and tells how many there were.</summary>
    public int KillLeftBehind()
    {
        var killed = 0;

        TryFiles(() =>
        {
            if (!Directory.Exists(folder)) return;

            foreach (var path in Directory.EnumerateFiles(folder, "*.json"))
            {
                if (KillIfLeftBehind(path)) killed++;
            }
        });

        return killed;
    }

    private static bool KillIfLeftBehind(string path)
    {
        // Another Flint on this machine still uses its own
        var record = Read(path);
        if (record is { Owner.IsRunning: true }) return false;

        var isRunning = record is { Chrome.IsRunning: true };
        if (isRunning) record!.Chrome.Kill();
        File.Delete(path);
        RemoveProfile(record?.Profile);

        return isRunning;
    }

    // A note on disk is no reason to delete anything but such a folder
    private static void RemoveProfile(string? path)
    {
        if (path is null) return;

        var folder = new DirectoryInfo(path);
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        var isProfile = folder.Name.StartsWith(ProfilePrefix, StringComparison.Ordinal)
            && folder.Parent?.FullName == temporary;

        if (isProfile && folder.Exists) folder.Delete(recursive: true);
    }

    private static ChromeRecord? Read(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<ChromeRecord>(File.ReadAllText(path));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void TryFiles(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogFailed(folder, exception);
        }
    }

    private string PathOf(ProcessIdentity chrome) =>
        Path.Combine(folder, $"{chrome.Id.ToString(CultureInfo.InvariantCulture)}.json");

    [LoggerMessage(Level = LogLevel.Warning, Message = "The notes on running Chromes in {Folder} can't be used")]
    private partial void LogFailed(string folder, Exception exception);
}
