namespace Crawlstone.Engine.Extraction.Options;

/// <summary>
/// How a provider is told the shape of an answer; Crawlstone checks the answer either way.
/// </summary>
public enum StructuredOutput
{
    /// <summary>
    /// The provider gets the schema, and is asked for JSON, then for text, only once it has refused one.
    /// </summary>
    Auto,

    /// <summary>
    /// The provider gets the schema as the format of the answer.
    /// </summary>
    Schema,

    /// <summary>
    /// The provider is asked for any JSON, or for text once it has refused that, with the schema in the prompt.
    /// </summary>
    Json
}
