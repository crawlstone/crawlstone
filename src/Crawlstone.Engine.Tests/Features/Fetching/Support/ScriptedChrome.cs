namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

/// <summary>
/// The real Chrome behind a script that decides about its sandbox, since what a machine allows differs. It notes how
/// it was started.
/// </summary>
internal sealed class ScriptedChrome : IDisposable
{
    public const string Sandboxed = "sandboxed";

    public const string Unprotected = "unprotected";

    private const string Refuse =
        "echo 'FATAL: No usable sandbox! If you are running on Ubuntu 23.10+' >&2; exit 1";

    private const UnixFileMode Executable =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("crawlstone-chrome-script-");

    // `sandboxed` is what the script does when nobody asked for `--no-sandbox`
    private ScriptedChrome(string chrome, string sandboxed)
    {
        Path = System.IO.Path.Combine(_folder.FullName, "chrome");
        File.WriteAllText(Path, $"""
            #!/bin/sh
            case " $* " in
              *" --no-sandbox "*) echo {Unprotected} >> "{Starts}"; exec "{chrome}" "$@" ;;
            esac
            echo {Sandboxed} >> "{Starts}"
            {sandboxed}
            """);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Path, Executable);
    }

    public string Path { get; }

    private string Starts => System.IO.Path.Combine(_folder.FullName, "starts");

    /// <summary>As on a system without user namespaces, in Chrome's words.</summary>
    public static ScriptedChrome WithoutSandbox(string chrome) =>
        new(chrome, Refuse);

    /// <summary>As on a system that allows it; the tests may run as root, whom Chrome refuses one.</summary>
    public static ScriptedChrome WithSandbox(string chrome) =>
        new(chrome, $"exec \"{chrome}\" --no-sandbox \"$@\"");

    /// <summary>As on a system that has no namespace left at the second start.</summary>
    public static ScriptedChrome WithSandboxOnce(string chrome) =>
        new(chrome, $"""
            [ $(wc -l < "$(dirname "$0")/starts") = 1 ] && exec "{chrome}" --no-sandbox "$@"
            {Refuse}
            """);

    public static ScriptedChrome Broken(string chrome) => new(chrome, "exit 1");

    public string[] ReadStarts() => File.ReadAllLines(Starts);

    public void Dispose() => _folder.Delete(recursive: true);
}
