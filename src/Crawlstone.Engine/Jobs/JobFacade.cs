namespace Crawlstone.Engine.Jobs;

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
