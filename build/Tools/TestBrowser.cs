using System.IO.Compression;
using System.Security.Cryptography;
using Fallout.Common;
using Fallout.Common.IO;
using static Fallout.Common.IO.HttpTasks;

namespace Tools;

/// <summary>The Chromium the tests run in, in one folder for all worktrees.</summary>
static class TestBrowser
{
    // Chromium's build where Chrome 159 branched off. Change it with Chrome's major version, and the checksum with it
    const string Revision = "1739867";
    const string Sha256 = "e3dc14d0c796c4cff0a2e67e1d2d384a5228ab7e6adb4d4822d813772e4b8b4b";

    const string Url =
        $"https://storage.googleapis.com/chromium-browser-snapshots/Linux_x64/{Revision}/chrome-linux.zip";

    static AbsolutePath Folder =>
        EnvironmentInfo.SpecialFolder(SpecialFolders.UserProfile)
        / ".cache" / "crawlstone" / $"chromium-{Revision}";

    public static AbsolutePath Executable => Folder / "chrome";

    public static bool IsInstalled => Executable.FileExists();

    public static async Task InstallAsync(AbsolutePath temporaryFolder)
    {
        var archive = temporaryFolder / "chromium.zip";
        await HttpDownloadFileAsync(Url, archive, clientConfigurator: WithTimeForTheDownload);
        CheckHash(archive);
        Unpack(archive);
        archive.DeleteFile();
    }

    static HttpClient WithTimeForTheDownload(HttpClient client)
    {
        client.Timeout = TimeSpan.FromMinutes(10);
        return client;
    }

    static void CheckHash(AbsolutePath archive)
    {
        using var content = File.OpenRead(archive);
        var hash = Convert.ToHexStringLower(SHA256.HashData(content));
        Assert.True(hash == Sha256, $"{Url} has the checksum {hash}, not {Sha256}");
    }

    static void Unpack(AbsolutePath archive)
    {
        AbsolutePath partial = $"{Folder}.{Environment.ProcessId}.part";
        partial.CreateOrCleanDirectory();

        try
        {
            ZipFile.ExtractToDirectory(archive, partial);

            // One rename, so no run finds half a browser
            Directory.Move(partial / "chrome-linux", Folder);
        }
        catch (IOException) when (IsInstalled)
        {
            // Another worktree was faster, and its browser is the same
        }
        finally
        {
            partial.DeleteDirectory();
        }
    }
}
