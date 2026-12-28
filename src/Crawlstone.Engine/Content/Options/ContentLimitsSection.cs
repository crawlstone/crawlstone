using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Content.Options;

/// <summary>
/// <see cref="ContentLimitsOptions"/> as the dashboard edits them.
/// </summary>
public static class ContentLimitsSection
{
    public static EditableSection Editable { get; } = new(
        ContentLimitsOptions.Section,
        "Content",
        [
            new(
                Name: nameof(ContentLimitsOptions.ParallelDocuments),
                Label: "Documents at once",
                Help: "How many pages, PDFs and Word documents are read at the same time, each with up to 2 GB of "
                    + "memory."),
            new(
                Name: nameof(ContentLimitsOptions.MaxDocumentPages),
                Label: "Pages per document",
                Help: "How many pages of a PDF or Word document are read at most.")
            {
                Unit = "pages"
            },
            new(
                Name: nameof(ContentLimitsOptions.MaxMarkdownMegabytes),
                Label: "Markdown size",
                Help: "Longer Markdown is cut between two blocks, with a warning.")
            {
                Unit = "MB"
            }
        ])
    {
        Description = "How much of a page or a document is read, and how many at once."
    };
}
