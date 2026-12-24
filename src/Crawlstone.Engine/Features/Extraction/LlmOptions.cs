using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Extraction;

[RuntimeSettings("Llm", Title = "LLM", Order = 40)]
public sealed class LlmOptions : IValidatableObject
{
    [Setting(
        "Address",
        "Where an OpenAI-compatible API answers, such as https://api.openai.com/v1. Empty to do without a model.")]
    public string BaseUrl { get; set; } = "";

    // What can't stand in a header is no key; the message never quotes the value
    [Setting("API key", "The key of the model provider. Empty when it needs none.", Secret = true)]
    [RegularExpression(@"^\s*[\x21-\x7E]*\s*$", ErrorMessage = "A key holds no spaces or special characters.")]
    public string ApiKey { get; set; } = "";

    [Setting("Model", "The model's name as the provider writes it."), StringLength(200)]
    public string Model { get; set; } = "";

    [Setting("Page size", "What a model reads of a page at most; the rest is cut off.", Unit = "tokens")]
    [Range(1_000, 2_000_000)]
    public int MaxInputTokens { get; set; } = 60_000;

    [Setting("Answer size", "How long an answer can be.", Unit = "tokens"), Range(100, 200_000)]
    public int MaxOutputTokens { get; set; } = 8_000;

    [Setting("Timeout", "How long a model has for one page, also within a longer request.", Unit = "seconds")]
    [Range(5, 300)]
    public int TimeoutSeconds { get; set; } = 90;

    [Setting(
        "Pages at once",
        "How many pages a model reads at the same time; those of jobs get half, so that single scrapes come through.")]
    [Range(1, 256)]
    public int ConcurrentPages { get; set; } = 16;

    [Setting("Temperature", "0 for the steadiest answers. Some models take only 1."), Range(0.0, 2.0)]
    public double Temperature { get; set; }

    [Setting(
        "Structured output",
        "Whether the provider gets the JSON Schema itself, or is asked for JSON with the schema in the prompt.")]
    public StructuredOutput StructuredOutput { get; set; } = StructuredOutput.Auto;

    /// <summary>Whether there is a model to ask; a key is not needed everywhere.</summary>
    public bool NamesModel() => BaseUrl.Trim().Length > 0 && Model.Trim().Length > 0;

    /// <summary>Of the pages at once, how many can be of jobs. A single one has to do for all.</summary>
    public int PagesOfJobs() => Math.Max(1, ConcurrentPages / 2);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaseUrl.Trim().Length > 0 && !IsWebAddress(BaseUrl.Trim()))
            yield return new ValidationResult(
                "Enter an http or https address without a user name, a query or a fragment.", [nameof(BaseUrl)]);
    }

    // A password in the address would end up in spans, and a query is lost when the path is added
    private static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var address)
        && address is { Scheme: "http" or "https", Host.Length: > 0, UserInfo: "", Query: "", Fragment: "" };
}
