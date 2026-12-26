using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Content.Documents;

/// <summary>
/// How a process ended that gave no answer.
/// </summary>
/// <param name="Code">Exit code of the process.</param>
/// <param name="Complaint">Start of what it wrote to stderr, <c>null</c> when nothing.</param>
public sealed record DocumentExit(int Code, string? Complaint)
{
    // .NET ends itself with it, whether the document or the installation is at fault
    private const int Aborted = 134;

    // What .NET writes first when the code that reads a document took it down
    private static readonly string[] Crashes = ["Stack overflow", "Fatal error"];

    private static readonly string[] OutOfMemory =
        ["Out of memory", "Unhandled exception. System.OutOfMemoryException"];

    /// <summary>
    /// The error for the caller; blames the document only for what one can do, else Crawlstone.
    /// </summary>
    public CrawlstoneError Error
    {
        get
        {
            if (StartsWithOneOf(OutOfMemory)) return TooLarge;

            return StartsWithOneOf(Crashes)
                ? Damaged
                : new CrawlstoneError(ErrorCode.Internal, "Crawlstone could not read the document, its log says why.");
        }
    }

    /// <summary>
    /// The error for a document that is damaged.
    /// </summary>
    public static CrawlstoneError Damaged { get; } =
        new(ErrorCode.Unprocessable, "The document is damaged and can't be read.");

    /// <summary>
    /// The error for a document that takes too much memory.
    /// </summary>
    public static CrawlstoneError TooLarge { get; } =
        new(ErrorCode.TooLarge, "The document takes more memory than Crawlstone gives it.");

    private bool StartsWithOneOf(string[] starts) =>
        Code == Aborted && starts.Any(start => Complaint?.StartsWith(start, StringComparison.Ordinal) == true);
}
