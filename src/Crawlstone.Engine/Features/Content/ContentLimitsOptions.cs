using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Content;

[RuntimeSettings("Content", Order = 120)]
public sealed class ContentLimitsOptions
{
    // A large page takes up to 1.5 GB while it is read
    private const long MemoryPerDocument = 2L * 1024 * 1024 * 1024;

    [Setting("Parallel documents", "How many pages, PDFs and Word documents are read at the same time.")]
    [Range(1, 256)]
    public int ParallelDocuments { get; set; } =
        ParallelIn(Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);

    [Setting("Document pages", "How many pages of a document are read at most.", Unit = "pages")]
    [Range(1, 10_000)]
    public int MaxDocumentPages { get; set; } = 500;

    [Setting("Markdown size", "Longer Markdown is cut between two blocks, with a warning.", Unit = "MB")]
    [Range(1, 100)]
    public int MaxMarkdownMegabytes { get; set; } = 10;

    /// <summary>One document for each processor, as far as the memory goes.</summary>
    public static int ParallelIn(int processors, long memory) =>
        (int)Math.Clamp(memory / MemoryPerDocument, 1, Math.Min(processors, 256));
}
