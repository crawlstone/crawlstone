namespace Crawlstone.Engine.Infrastructure.Json;

/// <summary>A converter that says what it reads, for the caller who sent something else.</summary>
public interface IExplainedConverter
{
    // Completes "`field` must be ..."
    string Expected { get; }
}
