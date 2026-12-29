using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Extraction.Options;

/// <summary>
/// <see cref="LlmOptions"/> as the dashboard edits them.
/// </summary>
public static class LlmSection
{
    public static EditableSection Editable { get; } = new(
        LlmOptions.Section,
        "Language model",
        [
            new(
                Name: nameof(LlmOptions.BaseUrl),
                Label: "Address",
                Help: "Where an OpenAI-compatible API answers, such as https://api.openai.com/v1 or "
                    + "https://api.anthropic.com/v1. Empty to do without a model."),
            new(
                Name: nameof(LlmOptions.ApiKey),
                Label: "API key",
                Help: "The key of the model provider. Not every provider needs one.",
                IsSecret: true)
            {
                SentTo = nameof(LlmOptions.BaseUrl)
            },
            new(
                Name: nameof(LlmOptions.Model),
                Label: "Model",
                Help: "The model's name as the provider writes it."),
            new(
                Name: nameof(LlmOptions.MaxInputTokens),
                Label: "Page size",
                Help: "What a model reads of a page at most. The rest is cut off.")
            {
                Unit = "tokens"
            },
            new(
                Name: nameof(LlmOptions.MaxOutputTokens),
                Label: "Answer size",
                Help: "How long an answer can be.")
            {
                Unit = "tokens"
            },
            new(
                Name: nameof(LlmOptions.TimeoutSeconds),
                Label: "Timeout",
                Help: "How long a model has for one page, also within a longer request.")
            {
                Unit = "seconds"
            },
            new(
                Name: nameof(LlmOptions.ConcurrentPages),
                Label: "Pages at once",
                Help: "How many pages a model reads at the same time. Jobs get half of them, so that single "
                    + "scrapes come through."),
            new(
                Name: nameof(LlmOptions.Temperature),
                Label: "Temperature",
                Help: "0 for the steadiest answers. A model that refuses it is asked without one."),
            new(
                Name: nameof(LlmOptions.StructuredOutput),
                Label: "Structured output",
                Help: "Whether the provider gets the JSON Schema itself, or is asked for JSON with the schema in "
                    + "the prompt.")
            {
                Choices =
                [
                    new(nameof(StructuredOutput.Auto), "Automatic"),
                    new(nameof(StructuredOutput.Schema), "Always the schema"),
                    new(nameof(StructuredOutput.Json), "Schema in the prompt")
                ]
            }
        ])
    {
        Description = "Which model writes summaries and picks out JSON, and how much it may do."
    };
}
