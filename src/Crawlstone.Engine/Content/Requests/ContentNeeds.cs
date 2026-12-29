namespace Crawlstone.Engine.Content.Requests;

/// <summary>
/// Which parts of a page are wanted; metadata and discovered links are always there.
/// </summary>
[Flags]
public enum ContentNeeds
{
    /// <summary>
    /// No part besides metadata and discovered links.
    /// </summary>
    Nothing = 0,
    /// <summary>
    /// The content as markdown.
    /// </summary>
    Markdown = 1,
    /// <summary>
    /// The cleaned HTML.
    /// </summary>
    Html = 2,
    /// <summary>
    /// The HTML as it was fetched.
    /// </summary>
    RawHtml = 4,
    /// <summary>
    /// The links of the page.
    /// </summary>
    Links = 8,
    /// <summary>
    /// The images of the page.
    /// </summary>
    Images = 16,
    /// <summary>
    /// The email addresses of the page.
    /// </summary>
    Emails = 32,
    /// <summary>
    /// The phone numbers of the page.
    /// </summary>
    PhoneNumbers = 64,
    /// <summary>
    /// The attributes <c>ContentOptions.Attributes</c> names.
    /// </summary>
    Attributes = 128,
    /// <summary>
    /// The bytes themselves, so that a page nobody can read is no failure.
    /// </summary>
    Bytes = 256
}
