using System.ComponentModel.DataAnnotations;
using Flint.Infrastructure.Settings;

namespace Flint.Features.Content;

[RuntimeSettings("Content", Order = 120)]
public sealed class ContentLimitsOptions
{
    [Setting("Document pages", "How many pages of a document are read at most.", Unit = "pages")]
    [Range(1, 10_000)]
    public int MaxDocumentPages { get; set; } = 500;

    [Setting("Markdown size", "Longer Markdown is cut between two blocks, with a warning.", Unit = "MB")]
    [Range(1, 100)]
    public int MaxMarkdownMegabytes { get; set; } = 10;
}
