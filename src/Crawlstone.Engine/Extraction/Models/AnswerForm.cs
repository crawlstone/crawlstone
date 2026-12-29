namespace Crawlstone.Engine.Extraction.Models;

// How a provider is asked for JSON, the strictest first
internal enum AnswerForm
{
    Schema,

    // Any JSON, with the schema in the prompt
    Json,

    // No format at all, with the schema in the prompt; every provider takes that
    Text
}
