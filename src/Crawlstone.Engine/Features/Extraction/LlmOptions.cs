namespace Crawlstone.Engine.Features.Extraction;

public sealed class LlmOptions
{
    public const string Section = "Crawlstone:Llm";

    // Where an OpenAI-compatible API answers, such as https://api.openai.com/v1. Empty to do without a model.
    public string BaseUrl { get; set; } = "";

    // The key of the model provider. Empty when it needs none.
    public string ApiKey { get; set; } = "";

    // The model's name as the provider writes it
    public string Model { get; set; } = "";

    // What a model reads of a page at most; the rest is cut off, in tokens
    public int MaxInputTokens { get; set; } = 60_000;

    // How long an answer can be, in tokens
    public int MaxOutputTokens { get; set; } = 8_000;

    // How long a model has for one page, also within a longer request, in seconds
    public int TimeoutSeconds { get; set; } = 90;

    // How many pages a model reads at the same time; those of jobs get half, so that single scrapes come through
    public int ConcurrentPages { get; set; } = 16;

    // 0 for the steadiest answers. Some models take only 1.
    public double Temperature { get; set; }

    // Whether the provider gets the JSON Schema itself, or is asked for JSON with the schema in the prompt
    public StructuredOutput StructuredOutput { get; set; } = StructuredOutput.Auto;

    /// <summary>Whether there is a model to ask; a key is not needed everywhere.</summary>
    public bool NamesModel() => BaseUrl.Trim().Length > 0 && Model.Trim().Length > 0;

    /// <summary>Of the pages at once, how many can be of jobs. A single one has to do for all.</summary>
    public int PagesOfJobs() => Math.Max(1, ConcurrentPages / 2);
}
