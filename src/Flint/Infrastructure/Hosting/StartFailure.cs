using System.Reflection;
using Flint.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace Flint.Infrastructure.Hosting;

/// <summary>Why Flint did not start, in words for whoever runs it.</summary>
public static class StartFailure
{
    public static string ReasonOf(Exception exception) =>
        exception switch
        {
            AggregateException several => string.Join("; ", several.InnerExceptions.Select(ReasonOf)),
            OptionsValidationException invalid => string.Join("; ", NamedFailuresOf(invalid)),
            _ => WithCause(exception)
        };

    private static IEnumerable<string> NamedFailuresOf(OptionsValidationException invalid) =>
        invalid.Failures.Select(failure => Name(invalid, failure));

    // A library's outer message says that something failed, the innermost one says what
    private static string WithCause(Exception exception)
    {
        var cause = exception.GetBaseException().Message;

        return exception.Message.Contains(cause, StringComparison.Ordinal)
            ? exception.Message
            : $"{exception.Message} {cause}";
    }

    // The dashboard names a runtime setting by its label, which two sections can share and no `.env` knows
    private static string Name(OptionsValidationException invalid, string failure)
    {
        if (!invalid.OptionsType.IsDefined(typeof(RuntimeSettingsAttribute))) return failure;

        var section = SettingsSection.Of(invalid.OptionsType);
        var setting = section.Settings
            .Where(setting => failure.Contains(setting.Label, StringComparison.Ordinal))
            .MaxBy(setting => setting.Label.Length);

        return $"{RuntimeSettingsRegistration.KeyOf(setting?.Path ?? section.Name)}: {failure}";
    }
}
