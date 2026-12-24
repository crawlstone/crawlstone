using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

public sealed class BraveOptions
{
    // What can't stand in a header is no key; the message never quotes the value
    [Setting("Brave API key", "The key of the Brave search API. Empty to do without it.", Secret = true)]
    [RegularExpression(@"^\s*[\x21-\x7E]*\s*$", ErrorMessage = "A key holds no spaces or special characters.")]
    public string ApiKey { get; set; } = "";
}
