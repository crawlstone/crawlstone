namespace Crawlstone.Engine.Content.Encodings;

/// <summary>
/// What a fetched body is.
/// </summary>
public enum DocumentKind
{
    /// <summary>
    /// An HTML page.
    /// </summary>
    Html,
    /// <summary>
    /// A PDF.
    /// </summary>
    Pdf,
    /// <summary>
    /// A Word document.
    /// </summary>
    Docx,
    /// <summary>
    /// An Excel workbook.
    /// </summary>
    Xlsx,
    /// <summary>
    /// A PowerPoint presentation.
    /// </summary>
    Pptx,
    /// <summary>
    /// JSON.
    /// </summary>
    Json,
    /// <summary>
    /// XML.
    /// </summary>
    Xml,
    /// <summary>
    /// Plain text.
    /// </summary>
    Text,
    /// <summary>
    /// Markdown.
    /// </summary>
    Markdown,
    /// <summary>
    /// A file of the old Office, or a new one with a password.
    /// </summary>
    OldOffice,
    /// <summary>
    /// Anything Crawlstone cannot read.
    /// </summary>
    Unsupported
}
