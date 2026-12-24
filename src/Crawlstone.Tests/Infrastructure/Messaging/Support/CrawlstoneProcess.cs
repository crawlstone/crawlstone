using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Tests.Testing.Site;

namespace Crawlstone.Tests.Infrastructure.Messaging.Support;

// The app in a process of its own, which a test can pause and kill. Who kills the runner itself ends these by hand, with
// `pkill -f 'Crawlstone.dll --urls http://127.0.0.1:0'`: they run on, though their database goes a moment later.
public sealed class CrawlstoneProcess : IAsyncDisposable
{
    // .NET's own switch, as if the file system knew no locks
    private const string LocksOff = "DOTNET_SYSTEM_IO_DISABLEFILELOCKING";

    private const string Listening = "Now listening on: ";

    private readonly TaskCompletionSource<Uri> _address = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly ConcurrentQueue<string> _lines = new();

    private readonly HttpClient _client = new();

    private readonly Process _process;

    private CrawlstoneProcess(ProcessStartInfo start, string key)
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
        _process = new Process
        {
            StartInfo = start
        };

        _process.OutputDataReceived += (_, line) => Read(line.Data);
        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    public string Log => string.Join('\n', _lines);

    public static async Task<CrawlstoneProcess> StartAsync(
        string connectionString, string key, SiteHost site, DirectoryInfo temporary, bool hasLocks,
        CancellationToken cancellationToken)
    {
        var process = new CrawlstoneProcess(StartOf(connectionString, site, temporary, hasLocks), key);

        try
        {
            var address = process._address.Task;
            process._client.BaseAddress = await address.WaitAsync(Timeouts.Tracked, TimeProvider.System, cancellationToken);

            return process;
        }
        catch
        {
            await process.DisposeAsync();
            throw;
        }
    }

    private static ProcessStartInfo StartOf(string connectionString, SiteHost site, DirectoryInfo temporary, bool hasLocks)
    {
        var start = new ProcessStartInfo("dotnet", [typeof(Program).Assembly.Location, "--urls", "http://127.0.0.1:0"])
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = AppContext.BaseDirectory
        };

        // What the developer set for an app of their own
        var inherited = start.Environment.Keys
            .Where(name => name.StartsWith("Crawlstone__", StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var name in inherited.Concat(["HTTP_PROXY", "http_proxy", "HTTPS_PROXY", "https_proxy"]))
        {
            start.Environment.Remove(name);
        }

        start.Environment["TMPDIR"] = temporary.FullName;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment[$"ConnectionStrings__{PersistenceRegistration.ConnectionStringName}"] = connectionString;
        start.Environment["Crawlstone__Fetching__AllowedPrivateHosts__0"] = site.Url("/").Authority;
        start.Environment["Crawlstone__Fetching__HostDelayMs"] = "0";
        if (!hasLocks) start.Environment[LocksOff] = "1";

        return start;
    }

    private void Read(string? line)
    {
        if (line is not null) _lines.Enqueue(line);

        var at = line?.IndexOf(Listening, StringComparison.Ordinal) ?? -1;
        if (at >= 0) _address.TrySetResult(new Uri(line![(at + Listening.Length)..]));
    }

    public async Task<Guid> StartBatchAsync(IEnumerable<Uri> pages, CancellationToken cancellationToken)
    {
        var request = new
        {
            urls = pages
        };

        using var answer = await _client.PostAsJsonAsync("/api/v1/batches", request, cancellationToken);
        answer.EnsureSuccessStatusCode();
        var body = await answer.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

        return body.GetProperty("id").GetGuid();
    }

    // Nothing of the app runs on until the next signal, while the system answers for its connections
    public Task PauseAsync(CancellationToken cancellationToken) => SignalAsync("STOP", cancellationToken);

    public async Task KillAsync(CancellationToken cancellationToken)
    {
        _process.Kill();
        await _process.WaitForExitAsync(cancellationToken);
    }

    private async Task SignalAsync(string signal, CancellationToken cancellationToken)
    {
        using var kill = Process.Start("kill", [$"-{signal}", $"{_process.Id}"]);
        await kill.WaitForExitAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited) await KillAsync(CancellationToken.None);

        _process.Dispose();
        _client.Dispose();
    }
}
