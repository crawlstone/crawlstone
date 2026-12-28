namespace Crawlstone.Engine.Infrastructure.Security.Callers;

/// <summary>
/// What kind of caller asked for the work.
/// </summary>
public enum CallerKind
{
    /// <summary>
    /// A request with an API key.
    /// </summary>
    ApiKey,
    /// <summary>
    /// A person signed in to the dashboard, or Crawlstone itself.
    /// </summary>
    User,
    /// <summary>
    /// A running job, which scrapes its pages.
    /// </summary>
    Job
}
