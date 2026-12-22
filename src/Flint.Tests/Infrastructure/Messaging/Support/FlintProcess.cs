using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Flint.Infrastructure.Persistence;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Infrastructure.Messaging.Support;

// The app in a process of its own, which a test can pause and kill
public sealed class FlintProcess : IAsyncDisposable
{
    private const string Listening = "Now listening on: ";

    private readonly TaskCompletionSource<Uri> _address = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly HttpClient _client = new();

    private readonly Process _process;

    private FlintProcess(ProcessStartInfo start, string key)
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

    public static async Task<FlintProcess> StartAsync(
        string connectionString, string key, SiteHost site, DirectoryInfo temporary,
        CancellationToken cancellationToken)
    {
        var process = new FlintProcess(StartOf(connectionString, site, temporary), key);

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

    private static ProcessStartInfo StartOf(string connectionString, SiteHost site, DirectoryInfo temporary)
    {
        var start = new ProcessStartInfo("dotnet", [typeof(Program).Assembly.Location, "--urls", "http://127.0.0.1:0"])
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = AppContext.BaseDirectory
        };

        start.Environment["TMPDIR"] = temporary.FullName;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment[$"ConnectionStrings__{PersistenceRegistration.ConnectionStringName}"] = connectionString;
        start.Environment["Flint__Fetching__AllowedPrivateHosts__0"] = site.Url("/").Authority;
        start.Environment["Flint__Fetching__HostDelayMs"] = "0";

        foreach (var proxy in new[] { "HTTP_PROXY", "http_proxy", "HTTPS_PROXY", "https_proxy" })
        {
            start.Environment.Remove(proxy);
        }

        return start;
    }

    private void Read(string? line)
    {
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
