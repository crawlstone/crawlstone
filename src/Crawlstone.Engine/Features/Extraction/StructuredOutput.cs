namespace Crawlstone.Engine.Features.Extraction;

/// <summary>How a provider is told the shape of an answer; Crawlstone checks the answer either way.</summary>
public enum StructuredOutput
{
    // The schema, and JSON mode once the provider refused one
    Auto,

    Schema,

    // Any JSON, with the schema in the prompt
    Json
}
