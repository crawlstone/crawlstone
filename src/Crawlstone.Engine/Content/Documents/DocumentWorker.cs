using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Crawlstone.Engine.Content.Documents.Excel;
using Crawlstone.Engine.Content.Documents.Pdf;
using Crawlstone.Engine.Content.Documents.PowerPoint;
using Crawlstone.Engine.Content.Documents.Word;
using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Content.Documents;

/// <summary>
/// Reads one document in a process of its own, which <c>DocumentProcess</c> starts.
/// </summary>
public static class DocumentWorker
{
    public const string Command = "read-document";

    // The host stops a reader long before, unless it is gone itself
    private static readonly TimeSpan MaxLife = TimeSpan.FromSeconds(90);

    // Made before memory runs out
    private static readonly CrawlstoneError OutOfMemory = DocumentExit.TooLarge;

    // PdfPig leaves out what fails, and would take a page without its text for a scanned one
    private static CrawlstoneError? _limit;

    /// <summary>
    /// Reads the input, writes the answer and ends the process, before it builds a host.
    /// </summary>
    public static void Run()
    {
        if (Environment.GetCommandLineArgs() is not [_, Command, var kind, var maxPages, var parts]) return;

        using var life = new CancellationTokenSource(MaxLife, TimeProvider.System);
        life.Token.Register(Process.GetCurrentProcess().Kill);

        AppDomain.CurrentDomain.FirstChanceException += (_, thrown) => _limit ??= LimitOf(thrown.Exception);

        using var input = Console.OpenStandardInput();
        using var output = Console.OpenStandardOutput();
        var answer = Read(
            input, Enum.Parse<DocumentKind>(kind), int.Parse(maxPages, CultureInfo.InvariantCulture),
            Enum.Parse<DocumentParts>(parts));
        if (_limit is { } limit) answer = new DocumentAnswer(null, limit);

        JsonSerializer.Serialize(output, answer, DocumentJson.Options);
        output.Flush();
        Environment.Exit(0);
    }

    private static DocumentAnswer Read(Stream input, DocumentKind kind, int maxPages, DocumentParts parts)
    {
        try
        {
            using var body = new MemoryStream();
            input.CopyTo(body);

            var document = kind switch
            {
                DocumentKind.Pdf => PdfParser.Parse(body.ToArray(), maxPages, parts),
                DocumentKind.Xlsx => ExcelParser.Parse(body),
                DocumentKind.Pptx => PowerPointParser.Parse(body, maxPages),
                _ => WordParser.Parse(body)
            };
            return new DocumentAnswer(document, null);
        }
        catch (CrawlstoneException exception)
        {
            return new DocumentAnswer(null, exception.Error);
        }
        catch (Exception)
        {
            return new DocumentAnswer(null, DocumentExit.Damaged);
        }
    }

    private static CrawlstoneError? LimitOf(Exception exception) =>
        exception switch
        {
            OutOfMemoryException => OutOfMemory,
            CrawlstoneException { Error: { Code: ErrorCode.TooLarge } error } => error,
            _ => null
        };
}
