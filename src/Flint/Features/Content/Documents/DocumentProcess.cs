using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Content.Documents;

/// <summary>
/// Reads a document in a process of its own: one made to break its reader overflows the stack or loops where no token
/// is asked, which nothing in this process could stop.
/// </summary>
public sealed partial class DocumentProcess(ILogger logger)
{
    // The largest document tried took 0.3 GB
    private const long MaxHeapBytes = 1024L * 1024 * 1024;

    // The text of a document has its own limit, below this in any alphabet
    private const int MaxAnswerBytes = 256 * 1024 * 1024;

    // Nothing else of the environment is handed on, it holds the secrets of the app
    private static readonly string[] Inherited =
    [
        "PATH", "HOME", "TMPDIR", "LANG", "LD_LIBRARY_PATH", "DOTNET_ROOT", "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"
    ];

    // The one the app runs on, whether it was started by `dotnet` or by an executable of its own
    private static readonly string Runtime = Path.GetFullPath(
        Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet"));

    private static readonly string App = Path.Combine(AppContext.BaseDirectory, "Flint.dll");

    public async Task<ParsedDocument> ReadAsync(
        byte[] body, DocumentKind kind, int maxPages, CancellationToken cancellationToken)
    {
        using var process = new Process();
        process.StartInfo = StartOf(kind, maxPages);
        process.Start();

        // A read of a pipe does not end with its token, but with the process at its other end
        await using var stopping = cancellationToken.Register(process.Kill);

        try
        {
            var writing = WriteAsync(process, body, cancellationToken);
            var ignoring = process.StandardError.BaseStream.CopyToAsync(Stream.Null, cancellationToken);
            var answer = await ReadAnswerAsync(process, cancellationToken);
            await Task.WhenAll(writing, ignoring);
            await process.WaitForExitAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            return DocumentOf(process, answer);
        }
        finally
        {
            await StopAsync(process);
        }
    }

    private static ProcessStartInfo StartOf(DocumentKind kind, int maxPages)
    {
        var pages = maxPages.ToString(CultureInfo.InvariantCulture);
        var start = new ProcessStartInfo(Runtime, [App, DocumentWorker.Command, kind.ToString(), pages])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        SetEnvironment(start.Environment);
        return start;
    }

    private static void SetEnvironment(IDictionary<string, string?> environment)
    {
        foreach (var name in environment.Keys.Except(Inherited).ToList())
        {
            environment.Remove(name);
        }

        environment["DOTNET_STARTUP_HOOKS"] = App;
        environment["DOTNET_gcServer"] = "0";
        environment["DOTNET_gcConcurrent"] = "0";
        environment["DOTNET_EnableDiagnostics"] = "0";
        environment["DOTNET_GCHeapHardLimit"] = MaxHeapBytes.ToString("x", CultureInfo.InvariantCulture);
    }

    private static async Task WriteAsync(Process process, byte[] body, CancellationToken cancellationToken)
    {
        try
        {
            await process.StandardInput.BaseStream.WriteAsync(body, cancellationToken);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // It ended before it took everything, which its answer or its exit code tells
        }
    }

    private static async Task<byte[]> ReadAnswerAsync(Process process, CancellationToken cancellationToken)
    {
        using var answer = new MemoryStream();
        var buffer = new byte[81_920];
        var output = process.StandardOutput.BaseStream;

        while (await output.ReadAsync(buffer, cancellationToken) is > 0 and var read)
        {
            if (answer.Length + read > MaxAnswerBytes)
                throw Failed(ErrorCode.TooLarge, "The document holds more text than Flint can read.");

            answer.Write(buffer, 0, read);
        }

        return answer.ToArray();
    }

    private ParsedDocument DocumentOf(Process process, byte[] json)
    {
        if (process.ExitCode != 0)
        {
            LogBroken(process.ExitCode);
            throw Failed(ErrorCode.Unprocessable, "The document is damaged and can't be read.");
        }

        var answer = JsonSerializer.Deserialize<DocumentAnswer>(json, DocumentJson.Options);
        return answer?.Document ?? throw new FlintException(answer!.Error!);
    }

    // The place of the document is free only once its process is gone
    private static async Task StopAsync(Process process)
    {
        if (!process.HasExited) process.Kill();

        await process.WaitForExitAsync(CancellationToken.None);
    }

    private static FlintException Failed(ErrorCode code, string message) => new(new FlintError(code, message));

    [LoggerMessage(Level = LogLevel.Warning, Message = "The process that read a document ended with code {ExitCode}")]
    private partial void LogBroken(int exitCode);
}
