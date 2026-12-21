using System.ComponentModel.DataAnnotations;
using Flint.Infrastructure.Settings;

namespace Flint.Features.ApiKeys;

[RuntimeSettings("Limits", Order = 100)]
public sealed class LimitsOptions
{
    [Setting("Requests", "How many requests a key without a limit of its own may send.", Unit = "per minute")]
    [Range(1, ApiKeyRules.MaxRequestsPerMinute)]
    public int RequestsPerMinute { get; set; } = 300;

    [Setting("Status requests", "How often a key may ask how a job is doing, on top.", Unit = "per minute")]
    [Range(1, ApiKeyRules.MaxRequestsPerMinute)]
    public int StatusRequestsPerMinute { get; set; } = 1_500;
}
