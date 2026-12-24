using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

public sealed class SearXngOptions : IValidatableObject
{
    [Setting("SearXNG address", "Where SearXNG answers, with JSON among its formats. Empty to do without it.")]
    public string BaseUrl { get; set; } = "http://searxng:8080";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaseUrl.Length > 0 && !IsBaseAddress(BaseUrl))
            yield return new ValidationResult(
                "Enter an http or https URL without a password or a query.", [nameof(BaseUrl)]);
    }

    private static bool IsBaseAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
        && url.UserInfo.Length == 0
        && url.Query.Length == 0
        && url.Fragment.Length == 0;
}
