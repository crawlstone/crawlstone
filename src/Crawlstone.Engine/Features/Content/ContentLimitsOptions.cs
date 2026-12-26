namespace Crawlstone.Engine.Features.Content;

/// <summary>
/// Settings that bound how much is read at once and how long results get.
/// </summary>
public sealed class ContentLimitsOptions
{
    /// <summary>
    /// Name of the configuration section.
    /// </summary>
    public const string Section = "Crawlstone:Content";

    // A large page takes up to 1.5 GB while it is read
    private const long MemoryPerDocument = 2L * 1024 * 1024 * 1024;

    /// <summary>
    /// How many pages, PDFs and Word documents are read at the same time.
    /// </summary>
    public int ParallelDocuments { get; set; } =
        ParallelIn(Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);

    /// <summary>
    /// The most pages read of one document.
    /// </summary>
    public int MaxDocumentPages { get; set; } = 500;

    /// <summary>
    /// Longest markdown in MB; longer is cut between two blocks, with a warning.
    /// </summary>
    public int MaxMarkdownMegabytes { get; set; } = 10;

    /// <summary>
    /// One document for each processor, as far as the memory goes.
    /// </summary>
    public static int ParallelIn(int processors, long memory) =>
        (int)Math.Clamp(memory / MemoryPerDocument, 1, Math.Min(processors, 256));
}
