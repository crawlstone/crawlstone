using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

public sealed class SampleProvider : IValidatableObject
{
    [Setting("Base URL", "Where the provider answers."), Url]
    public string BaseUrl { get; set; } = "https://provider.example";

    [Setting("API key", "What the provider knows Crawlstone by.", Secret = true)]
    public string ApiKey { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ApiKey.Length > 0 && BaseUrl.StartsWith("http://", StringComparison.Ordinal))
            yield return new ValidationResult("An API key needs an https base URL.");
    }
}
