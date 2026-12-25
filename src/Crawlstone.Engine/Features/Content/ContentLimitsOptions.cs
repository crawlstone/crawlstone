namespace Crawlstone.Engine.Features.Content;

public sealed class ContentLimitsOptions
{
    public const string Section = "Crawlstone:Content";

    // A large page takes up to 1.5 GB while it is read
    private const long MemoryPerDocument = 2L * 1024 * 1024 * 1024;

    // How many pages, PDFs and Word documents are read at the same time
    public int ParallelDocuments { get; set; } =
        ParallelIn(Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);

    // How many pages of a document are read at most
    public int MaxDocumentPages { get; set; } = 500;

    // Longer Markdown is cut between two blocks, with a warning, in MB
    public int MaxMarkdownMegabytes { get; set; } = 10;

    /// <summary>One document for each processor, as far as the memory goes.</summary>
    public static int ParallelIn(int processors, long memory) =>
        (int)Math.Clamp(memory / MemoryPerDocument, 1, Math.Min(processors, 256));
}
