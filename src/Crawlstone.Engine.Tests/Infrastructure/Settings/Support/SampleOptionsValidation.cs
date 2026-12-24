using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

// Refuses one key and, as a careless validator would, says which
public sealed class SampleOptionsValidation : IValidateOptions<SampleOptions>
{
    public const string RefusedPrefix = "refused-";

    public ValidateOptionsResult Validate(string? name, SampleOptions options) =>
        options.Provider.ApiKey.StartsWith(RefusedPrefix, StringComparison.Ordinal)
            ? ValidateOptionsResult.Fail($"The key {options.Provider.ApiKey} is not accepted.")
            : ValidateOptionsResult.Success;
}
