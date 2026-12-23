using System.Reflection;
using System.Net.Sockets;
using Crawlstone.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Crawlstone.Infrastructure.Hosting;

/// <summary>Why Crawlstone did not start, in words for whoever runs it.</summary>
public static class StartFailure
{
    private const string DatabaseProblem =
        "The database can't be used: check ConnectionStrings:Crawlstone, or POSTGRES_PASSWORD with docker compose.";

    public static string ReasonOf(Exception exception) =>
        exception switch
        {
            AggregateException several => string.Join("; ", several.InnerExceptions.Select(ReasonOf)),
            OptionsValidationException invalid => string.Join("; ", NamedFailuresOf(invalid)),
            _ when IsOfDatabase(exception) => $"{DatabaseProblem} {exception.GetBaseException().Message}",
            _ => WithCause(exception)
        };

    // Npgsql lets an unknown host through as it is, and nothing else looks one up before Crawlstone has started
    private static bool IsOfDatabase(Exception exception) =>
        exception.GetBaseException() is SocketException
        {
            SocketErrorCode: SocketError.HostNotFound or SocketError.TryAgain
        }
        || ChainOf(exception).Any(link => link is NpgsqlException);

    private static IEnumerable<Exception> ChainOf(Exception exception)
    {
        for (var link = exception; link is not null; link = link.InnerException)
        {
            yield return link;
        }
    }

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
