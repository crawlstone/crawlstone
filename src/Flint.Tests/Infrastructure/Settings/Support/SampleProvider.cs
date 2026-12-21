using System.ComponentModel.DataAnnotations;
using Flint.Infrastructure.Settings;

namespace Flint.Tests.Infrastructure.Settings.Support;

public sealed class SampleProvider
{
    [Setting("Base URL", "Where the provider answers."), Url]
    public string BaseUrl { get; set; } = "https://provider.example";

    [Setting("API key", "What the provider knows Flint by.", Secret = true)]
    public string ApiKey { get; set; } = "";
}
