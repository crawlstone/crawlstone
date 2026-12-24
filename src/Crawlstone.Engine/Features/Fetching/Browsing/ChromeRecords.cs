using System.Globalization;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Notes which Chromes run, so the next start ends those a killed Crawlstone left behind and removes their profiles. A
/// note that can't be written costs that only, never a page.
/// </summary>
internal partial class ChromeRecords(string folder, ILogger<ChromeRecords> logger)
{
    private const string ProfilePrefix = "playwright_chromiumdev_profile-";

    public static string DefaultFolder => Path.Combine(Path.GetTempPath(), "crawlstone-chrome");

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
        TryFiles(() => Forget(PathOf(chrome), profile));

    /// <summary>Ends each Chrome whose Crawlstone is gone and tells how many there were.</summary>
    public int KillLeftBehind()
    {
        var killed = 0;

        TryFiles(() =>
        {
            if (!Directory.Exists(folder)) return;

            foreach (var path in Directory.EnumerateFiles(folder, "*.json"))
            {
                // Each by itself, or one that can't be removed would keep all others
                TryFiles(() =>
                {
                    var record = Read(path);

                    // Another Crawlstone on this machine still uses its own
                    if (record is { Owner.IsRunning: true }) return;

                    if (KillIfRunning(record)) killed++;
                    Forget(path, record?.Profile);
                });
            }
        });

        return killed;
    }

    private static bool KillIfRunning(ChromeRecord? record)
    {
        if (record is not { Chrome.IsRunning: true }) return false;

        record.Chrome.Kill();

        return true;
    }

    // The note goes last: as long as the profile is there, the next start tries again
    private void Forget(string path, string? profile)
    {
        RemoveProfile(profile);
        File.Delete(path);
    }

    // A note on disk is no reason to delete anything but such a folder
    private void RemoveProfile(string? path)
    {
        if (path is null) return;

        var folder = new DirectoryInfo(path);
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        var isProfile = folder.Name.StartsWith(ProfilePrefix, StringComparison.Ordinal)
            && folder.Parent?.FullName == temporary;

        if (isProfile && folder.Exists) DeleteProfile(folder);
    }

    protected virtual void DeleteProfile(DirectoryInfo profile) => profile.Delete(recursive: true);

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
