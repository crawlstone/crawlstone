using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Content.Documents;

// A process of its own, since a hostile document overflows the stack or loops where no token is asked
/// <summary>
/// Reads a document in a process of its own, so one made to break its reader can be stopped.
/// </summary>
public sealed partial class DocumentProcess(DocumentRuntime runtime, ILogger logger)
{
    // The largest document tried took 0.3 GB
    private const long MaxHeapBytes = 1024L * 1024 * 1024;

    // The text of a document has its own limit, below this in any alphabet
    private const int MaxAnswerBytes = 256 * 1024 * 1024;

    // .NET names its reason first, the frames of an overflowing stack follow for megabytes
    private const int MaxComplaintBytes = 2_000;

    // Nothing else of the environment is handed on, it holds the secrets of the app
    private static readonly string[] Inherited =
    [
        "PATH", "HOME", "TMPDIR", "LANG", "LD_LIBRARY_PATH", "DOTNET_ROOT", "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"
    ];

    public async Task<ParsedDocument> ReadAsync(
        byte[] body, DocumentKind kind, int maxPages, CancellationToken cancellationToken,
        DocumentParts parts = DocumentParts.None)
    {
        using var process = Start(kind, maxPages, parts);
        LogStarted(process.Id, kind);

        // A process leaves the streams open that somebody read or wrote
        using var input = process.StandardInput.BaseStream;
        using var output = process.StandardOutput.BaseStream;
        using var errors = process.StandardError.BaseStream;

        // A read of a pipe does not end with its token, but with the process at its other end
        await using var stopping = cancellationToken.Register(process.Kill);
        var writing = WriteAsync(input, body, cancellationToken);
        var complaining = ReadComplaintAsync(errors, cancellationToken);

        try
        {
            var answer = await ReadAnswerAsync(output, cancellationToken);
            await Task.WhenAll(writing, complaining);
            await process.WaitForExitAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var complaint = await complaining;
            return DocumentOf(new DocumentExit(process.ExitCode, complaint), answer);
        }
        finally
        {
            await StopAsync(process);

            // Both still hold a stream, and what they fail with says nothing the answer did not
            await Task.WhenAll(writing, complaining).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private Process Start(DocumentKind kind, int maxPages, DocumentParts parts)
    {
        try
        {
            return Process.Start(StartOf(kind, maxPages, parts))!;
        }
        catch (Win32Exception exception)
        {
            LogNotStarted(exception);
            throw Failed(ErrorCode.Internal, "Crawlstone could not start to read the document, its log says why.");
        }
    }

    private ProcessStartInfo StartOf(DocumentKind kind, int maxPages, DocumentParts parts)
    {
        var pages = maxPages.ToString(CultureInfo.InvariantCulture);
        var start = new ProcessStartInfo(
            runtime.Host, [runtime.App, DocumentWorker.Command, kind.ToString(), pages, parts.ToString()])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        SetEnvironment(start.Environment);
        return start;
    }

    private void SetEnvironment(IDictionary<string, string?> environment)
    {
        foreach (var name in environment.Keys.Except(Inherited).ToList())
        {
            environment.Remove(name);
        }

        environment["DOTNET_STARTUP_HOOKS"] = typeof(DocumentWorker).Assembly.Location;
        environment["DOTNET_gcServer"] = "0";
        environment["DOTNET_gcConcurrent"] = "0";
        environment["DOTNET_EnableDiagnostics"] = "0";
        environment["DOTNET_GCHeapHardLimit"] = MaxHeapBytes.ToString("x", CultureInfo.InvariantCulture);
    }

    private static async Task WriteAsync(Stream input, byte[] body, CancellationToken cancellationToken)
    {
        try
        {
            await input.WriteAsync(body, cancellationToken);
            input.Close();
        }
        catch (IOException)
        {
            // It ended before it took everything, which its answer or its exit code tells
        }
    }

    private static async Task<byte[]> ReadAnswerAsync(Stream output, CancellationToken cancellationToken)
    {
        using var answer = new MemoryStream();
        var buffer = new byte[81_920];

        while (await output.ReadAsync(buffer, cancellationToken) is > 0 and var read)
        {
            if (answer.Length + read > MaxAnswerBytes)
                throw Failed(ErrorCode.TooLarge, "The document holds more text than Crawlstone can read.");

            answer.Write(buffer, 0, read);
        }

        return answer.ToArray();
    }

    // To its end, or the process would wait for a reader
    private static async Task<string?> ReadComplaintAsync(Stream errors, CancellationToken cancellationToken)
    {
        using var complaint = new MemoryStream();
        var buffer = new byte[4_096];

        while (await errors.ReadAsync(buffer, cancellationToken) is > 0 and var read)
        {
            var room = MaxComplaintBytes - (int)complaint.Length;
            complaint.Write(buffer, 0, Math.Min(read, room));
        }

        return MetadataText.Clean(Encoding.UTF8.GetString(complaint.ToArray()));
    }

    private ParsedDocument DocumentOf(DocumentExit exit, byte[] json)
    {
        if (exit.Code != 0)
        {
            LogBroken(exit.Code, exit.Complaint);
            throw new CrawlstoneException(exit.Error);
        }

        var answer = JsonSerializer.Deserialize<DocumentAnswer>(json, DocumentJson.Options);
        return answer?.Document ?? throw new CrawlstoneException(answer!.Error!);
    }

    // The place of the document is free only once its process is gone
    private static async Task StopAsync(Process process)
    {
        if (!process.HasExited) process.Kill();

        await process.WaitForExitAsync(CancellationToken.None);
    }

    private static CrawlstoneException Failed(ErrorCode code, string message) =>
        new(new CrawlstoneError(code, message));

    [LoggerMessage(Level = LogLevel.Debug, Message = "Process {ProcessId} reads a document of kind {Kind}")]
    private partial void LogStarted(int processId, DocumentKind kind);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The process that read a document ended with code {ExitCode}, it said: {Complaint}")]
    private partial void LogBroken(int exitCode, string? complaint);

    [LoggerMessage(Level = LogLevel.Error, Message = "The process that reads documents could not be started")]
    private partial void LogNotStarted(Exception exception);
}
