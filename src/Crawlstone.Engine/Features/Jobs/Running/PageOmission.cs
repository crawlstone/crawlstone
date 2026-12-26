namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Why a page is left out of its crawl.
/// </summary>
/// <param name="Code">The code the APIs show beside the error codes, such as <c>duplicate</c>.</param>
/// <param name="Message">Why, in a sentence.</param>
public sealed record PageOmission(string Code, string Message)
{
    /// <summary>
    /// The omission of a page that led to the address of another page of the crawl.
    /// </summary>
    public static PageOmission Duplicate { get; } =
        new("duplicate", "It led to an address that another page of this crawl has.");
}
