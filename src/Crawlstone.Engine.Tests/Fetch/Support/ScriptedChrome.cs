namespace Crawlstone.Engine.Tests.Fetch.Support;

// The real Chrome behind a script that decides about its sandbox, which machines differ in, and notes each start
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

    // As on a system without user namespaces, in Chrome's words
    public static ScriptedChrome WithoutSandbox(string chrome) =>
        new(chrome, Refuse);

    // As on a system that allows it; the tests may run as root, whom Chrome refuses one
    public static ScriptedChrome WithSandbox(string chrome) =>
        new(chrome, $"exec \"{chrome}\" --no-sandbox \"$@\"");

    // As on a system that has no namespace left at the second start
    public static ScriptedChrome WithSandboxOnce(string chrome) =>
        new(chrome, $"""
            [ $(wc -l < "$(dirname "$0")/starts") = 1 ] && exec "{chrome}" --no-sandbox "$@"
            {Refuse}
            """);

    // Starts, and never says which process it is at the first start: Chrome reads its orders from the third stream
    public static ScriptedChrome SilentOnce(string chrome) =>
        new(chrome, $"""
            [ $(wc -l < "$(dirname "$0")/starts") = 1 ] || exec "{chrome}" --no-sandbox "$@"
            sed -uz '/SystemInfo.getProcessInfo/d' <&3 | "{chrome}" --no-sandbox "$@" 3<&0
            """);

    public static ScriptedChrome Broken(string chrome) => new(chrome, "exit 1");

    public string[] ReadStarts() => File.ReadAllLines(Starts);

    public void Dispose() => _folder.Delete(recursive: true);
}
