using System.Security.Cryptography;
using Fallout.Common;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.DotNet;
using Serilog;
using static Fallout.Common.IO.HttpTasks;
using static Fallout.Common.Tools.DotNet.DotNetTasks;

partial class Build
{
    // The version of Chrome in deploy/Dockerfile. Change it and the checksum together
    const string BrowserVersion = "159.0.8154.112-1";
    const string BrowserSha256 = "d80a20197637712e6d93d28803e7dc24fff72e567571284d6c6c5a5f3bceff1c";

    const string BrowserUrl =
        "https://github.com/ungoogled-software/ungoogled-chromium-portablelinux/releases/download/"
        + $"{BrowserVersion}/ungoogled-chromium-{BrowserVersion}-x86_64_linux.tar.xz";

    [PathVariable]
    readonly Tool Tar;

    // Outside the repository, so that all worktrees share it
    static AbsolutePath BrowserDirectory =>
        EnvironmentInfo.SpecialFolder(SpecialFolders.UserProfile)
        / ".cache" / "crawlstone" / $"ungoogled-chromium-{BrowserVersion}";

    static AbsolutePath Browser => BrowserDirectory / "chrome";

    Target TestBrowser => _ => _
        .Description("Downloads the ungoogled-chromium the tests run in")
        .OnlyWhenStatic(() => !Browser.FileExists())
        .Executes(async () =>
        {
            var archive = TemporaryDirectory / "ungoogled-chromium.tar.xz";
            await HttpDownloadFileAsync(BrowserUrl, archive, clientConfigurator: WithTimeForTheBrowser);
            CheckBrowser(archive);
            UnpackBrowser(archive);
            Log.Information("Run single tests with CHROME_PATH={Browser}", Browser);
        });

    Target Test => _ => _
        .Description("Runs every test, which needs Docker and takes 10 to 17 minutes")
        .DependsOn(Compile, TestBrowser)
        .Executes(() => DotNetTest(_ => _
            .EnableNoBuild()
            .SetProcessEnvironmentVariable("CHROME_PATH", Browser)
            .SetProcessAdditionalArguments("--solution", Solution)));

    static HttpClient WithTimeForTheBrowser(HttpClient client)
    {
        client.Timeout = TimeSpan.FromMinutes(10);
        return client;
    }

    static void CheckBrowser(AbsolutePath archive)
    {
        using var content = File.OpenRead(archive);
        var hash = Convert.ToHexStringLower(SHA256.HashData(content));
        Assert.True(hash == BrowserSha256, $"{BrowserUrl} has the checksum {hash}, not {BrowserSha256}");
    }

    void UnpackBrowser(AbsolutePath archive)
    {
        AbsolutePath partial = $"{BrowserDirectory}.{Environment.ProcessId}.part";
        partial.CreateOrCleanDirectory();
        Tar($"-xJf {archive} -C {partial} --strip-components=1");
        archive.DeleteFile();

        // One rename, so no run finds half a browser. Another worktree may have been faster
        if (Browser.FileExists()) partial.DeleteDirectory();
        else Directory.Move(partial, BrowserDirectory);
    }
}
