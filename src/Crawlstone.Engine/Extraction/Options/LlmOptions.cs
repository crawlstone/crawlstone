namespace Crawlstone.Engine.Extraction.Options;

/// <summary>
/// Settings of the language model: its provider, limits and answer format.
/// </summary>
public sealed class LlmOptions
{
    /// <summary>
    /// Name of the configuration section.
    /// </summary>
    public const string Section = "Llm";

    /// <summary>
    /// Address of an OpenAI-compatible API, such as <c>https://api.openai.com/v1</c>; empty for no model.
    /// </summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>
    /// Key of the model provider, empty when it needs none.
    /// </summary>
    public string ApiKey { get; set; } = "";

    /// <summary>
    /// Name of the model as the provider writes it.
    /// </summary>
    public string Model { get; set; } = "";

    /// <summary>
    /// The most tokens of a request to a model, instructions and schema included; the page is cut to fit.
    /// </summary>
    public int MaxInputTokens { get; set; } = 60_000;

    /// <summary>
    /// The most tokens an answer can take.
    /// </summary>
    public int MaxOutputTokens { get; set; } = 8_000;

    /// <summary>
    /// Seconds a model has for one page, also within a longer request.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 90;

    /// <summary>
    /// Pages a model reads at the same time; those of jobs get half, so single scrapes get through.
    /// </summary>
    public int ConcurrentPages { get; set; } = 16;

    /// <summary>
    /// Sampling temperature, 0 for the steadiest answers; left out for a model that refuses it.
    /// </summary>
    public double Temperature { get; set; }

    /// <summary>
    /// Whether the provider gets the JSON Schema itself, or is asked for JSON with the schema in the prompt.
    /// </summary>
    public StructuredOutput StructuredOutput { get; set; } = StructuredOutput.Auto;

    /// <summary>
    /// Whether an address and a model are set; a key is not needed everywhere.
    /// </summary>
    public bool NamesModel() => BaseUrl.Trim().Length > 0 && Model.Trim().Length > 0;

    /// <summary>
    /// How many of the pages read at once can be of jobs: half of them, at least one.
    /// </summary>
    public int PagesOfJobs() => Math.Max(1, ConcurrentPages / 2);
}
