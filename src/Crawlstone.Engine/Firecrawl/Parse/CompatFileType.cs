namespace Crawlstone.Engine.Firecrawl.Parse;

/// <summary>
/// A type of file that can be parsed.
/// </summary>
/// <param name="Format">The short name of the type.</param>
/// <param name="Extensions">The file extensions with their dot, the usual one first.</param>
/// <param name="MimeTypes">The media types, the usual one first.</param>
public sealed record CompatFileType(
    string Format,
    IReadOnlyList<string> Extensions,
    IReadOnlyList<string> MimeTypes)
{
    /// <summary>
    /// Always a document, since Crawlstone reads no text in images.
    /// </summary>
    public string Kind => "document";

    /// <summary>
    /// Always <c>true</c>: what Crawlstone can't read is not listed.
    /// </summary>
    public bool Available => true;
}
