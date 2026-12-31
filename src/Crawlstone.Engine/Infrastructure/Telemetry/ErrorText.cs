using Crawlstone.Engine.Infrastructure.Errors;
using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>
/// What the exported telemetry says of an exception: its message, masked by <see cref="MaskedText"/>.
/// </summary>
public static class ErrorText
{
    // Their messages are sentences of their own, with what differs in quotes or no plain word
    private static readonly string[] Known =
    [
        "System", "Microsoft.AspNetCore", "Microsoft.Extensions", "Npgsql", "Marten", "JasperFx", "Wolverine"
    ];

    // These pass on the words of a model's or an identity provider
    private static readonly string[] Foreign =
    [
        "System.ClientModel", "Microsoft.AspNetCore.Authentication", "Microsoft.Extensions.AI"
    ];

    /// <summary>
    /// Null when the message can be anybody's words, as that of a page's script or a mail server.
    /// </summary>
    public static string? Of(Exception exception) =>
        exception switch
        {
            // Its message quotes what the caller sent, its code says as much
            CrawlstoneException known => known.Error.Code.ToString(),
            PostgresException refused => $"{MaskedText.Of(refused.Message)}{PlaceOf(refused)}",
            _ when IsKnown(exception) => MaskedText.Of(WithoutInner(exception)),
            _ => null
        };

    // The names are those of our own schema
    private static string PlaceOf(PostgresException refused)
    {
        string?[] names = [refused.TableName, refused.ConstraintName];
        var known = string.Join(", ", names.Where(name => !string.IsNullOrEmpty(name)));

        return known.Length > 0
            ? $" ({known})"
            : "";
    }

    private static bool IsKnown(Exception exception)
    {
        // The plain one is what a library throws that has no type of its own
        if (exception.GetType() == typeof(Exception)) return false;

        var name = exception.GetType().Namespace ?? "";
        return Known.Any(IsWithin) && !Foreign.Any(IsWithin);

        bool IsWithin(string parent) => name == parent || name.StartsWith($"{parent}.", StringComparison.Ordinal);
    }

    // Many repeat the messages of those inside, of which some may not be known
    private static string WithoutInner(Exception exception)
    {
        // It lists them all behind its own words
        if (exception is AggregateException { InnerExceptions: [var first, ..] })
            return exception.Message.Split($" ({first.Message}")[0];

        // The longest first, since one can be a part of another
        var unknown = AllInside(exception)
            .Where(inner => inner is CrawlstoneException || !IsKnown(inner))
            .Select(inner => inner.Message)
            .Where(message => message.Length > 0)
            .OrderByDescending(message => message.Length);

        return unknown.Aggregate(exception.Message, (left, message) => left.Replace(message, MaskedText.Mask));
    }

    private static IEnumerable<Exception> AllInside(Exception exception) =>
        InnerOf(exception).SelectMany(inner => AllInside(inner).Prepend(inner));

    /// <summary>
    /// Those directly inside, all of them for an <see cref="AggregateException"/>.
    /// </summary>
    public static IReadOnlyList<Exception> InnerOf(Exception exception) =>
        exception switch
        {
            AggregateException several => several.InnerExceptions,
            { InnerException: { } inner } => [inner],
            _ => []
        };
}
