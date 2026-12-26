using FluentValidation;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Validation;

/// <summary>
/// Checks options with their <c>IValidator</c>, and throws where none is registered.
/// </summary>
public sealed class FluentValidateOptions<TOptions>(IServiceProvider services, string? optionsName)
    : IValidateOptions<TOptions>
    where TOptions : class
{
    public ValidateOptionsResult Validate(string? name, TOptions options)
    {
        if (optionsName is not null && name != optionsName) return ValidateOptionsResult.Skip;

        ArgumentNullException.ThrowIfNull(options);

        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<IValidator<TOptions>>();
        var result = validator.Validate(options);
        if (result.IsValid) return ValidateOptionsResult.Success;

        // The messages alone: they name the setting, and the dashboard shows them under its field
        return ValidateOptionsResult.Fail(result.Errors.Select(error => error.ErrorMessage));
    }
}
