namespace Crawlstone.Engine.Content.Documents;

/// <summary>
/// What a caller wants of a PDF besides its content.
/// </summary>
[Flags]
public enum DocumentParts
{
    None = 0,
    /// <summary>
    /// The content of each page by itself.
    /// </summary>
    Pages = 1,
    /// <summary>
    /// A mark where a page begins, see <see cref="PageMark"/>.
    /// </summary>
    Marks = 2
}
