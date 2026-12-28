using System.Formats.Tar;
using System.Security.Cryptography;
using Fallout.Common;
using Fallout.Common.IO;
using SharpCompress.Compressors.Xz;
using static Fallout.Common.IO.HttpTasks;

namespace Tools;

/// <summary>The ungoogled-chromium the tests run in, in one folder for all worktrees.</summary>
static class TestBrowser
{
    // The version of Chrome in deploy/Dockerfile. Change it and the checksum together
    const string Version = "159.0.8154.112-1";
    const string Sha256 = "d80a20197637712e6d93d28803e7dc24fff72e567571284d6c6c5a5f3bceff1c";
    const string Build = $"ungoogled-chromium-{Version}-x86_64_linux";

    const string Url =
        "https://github.com/ungoogled-software/ungoogled-chromium-portablelinux/releases/download/"
        + $"{Version}/{Build}.tar.xz";

    static AbsolutePath Folder =>
        EnvironmentInfo.SpecialFolder(SpecialFolders.UserProfile)
        / ".cache" / "crawlstone" / $"ungoogled-chromium-{Version}";

    public static AbsolutePath Executable => Folder / "chrome";

    public static bool IsInstalled => Executable.FileExists();

    public static async Task InstallAsync(AbsolutePath temporaryFolder)
    {
        var archive = temporaryFolder / $"{Build}.tar.xz";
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
            using var compressed = File.OpenRead(archive);
            using var content = new XZStream(compressed);
            TarFile.ExtractToDirectory(content, partial, overwriteFiles: false);

            // One rename, so no run finds half a browser
            Directory.Move(partial / Build, Folder);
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
