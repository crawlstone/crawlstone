using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Flint.Features.Content.Documents.Pdf;
using Flint.Features.Content.Documents.Word;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Content.Documents;

/// <summary>Reads one document in a process of its own, which `DocumentProcess` starts.</summary>
public static class DocumentWorker
{
    public const string Command = "read-document";

    // The host stops a reader long before, unless it is gone itself
    private static readonly TimeSpan MaxLife = TimeSpan.FromSeconds(90);

    /// <summary>Reads the input, writes the answer and ends the process, before it builds a host.</summary>
    public static void Run()
    {
        if (Environment.GetCommandLineArgs() is not [_, Command, var kind, var maxPages]) return;

        using var life = new CancellationTokenSource(MaxLife, TimeProvider.System);
        life.Token.Register(Process.GetCurrentProcess().Kill);

        using var input = Console.OpenStandardInput();
        using var output = Console.OpenStandardOutput();
        var answer = Read(input, Enum.Parse<DocumentKind>(kind), int.Parse(maxPages, CultureInfo.InvariantCulture));

        JsonSerializer.Serialize(output, answer, DocumentJson.Options);
        output.Flush();
        Environment.Exit(0);
    }

    private static DocumentAnswer Read(Stream input, DocumentKind kind, int maxPages)
    {
        try
        {
            using var body = new MemoryStream();
            input.CopyTo(body);

            var document = kind == DocumentKind.Pdf
                ? PdfParser.Parse(body.ToArray(), maxPages)
                : WordParser.Parse(body);
            return new DocumentAnswer(document, null);
        }
        catch (FlintException exception)
        {
            return new DocumentAnswer(null, exception.Error);
        }
        catch (Exception exception) when (IsOutOfMemory(exception))
        {
            return Failed(ErrorCode.TooLarge, "The document takes more memory than Flint gives it.");
        }
        catch (Exception)
        {
            return Failed(ErrorCode.Unprocessable, "The document is damaged and can't be read.");
        }
    }

    private static bool IsOutOfMemory(Exception exception) =>
        exception is OutOfMemoryException || exception.InnerException is OutOfMemoryException;

    private static DocumentAnswer Failed(ErrorCode code, string message) => new(null, new FlintError(code, message));
}
