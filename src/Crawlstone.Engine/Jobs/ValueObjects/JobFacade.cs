namespace Crawlstone.Engine.Jobs.ValueObjects;

/// <summary>
/// The API a job was started through, whose shapes its webhook gets.
/// </summary>
public enum JobFacade
{
    Native,

    /// <summary>
    /// The Firecrawl compatible API.
    /// </summary>
    Compat
}
