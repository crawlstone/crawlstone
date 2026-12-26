namespace Crawlstone.Engine.Infrastructure.Json;

/// <summary>
/// A converter that says what it reads, for the caller who sent something else.
/// </summary>
public interface IExplainedConverter
{
    /// <summary>
    /// What the converter reads, in words that complete "<c>field</c> must be ...".
    /// </summary>
    string Expected { get; }
}
