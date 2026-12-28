using System.Collections;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

// All a span says, in one line that begins with the name of its operation
public static class SpanText
{
    public static string Of(System.Diagnostics.Activity span) =>
        string.Join(
            ' ',
            [
                span.OperationName,
                span.DisplayName,
                span.StatusDescription,
                span.TraceStateString,
                TextOf(span.TagObjects),
                TextOf(span.Baggage),
                .. span.Links.Select(link => $"{link.Context.TraceState} {TextOf(link.Tags ?? [])}"),
                .. span.Events.Select(happened => $"{happened.Name} {TextOf(happened.Tags)}")
            ]);

    private static string TextOf<TValue>(IEnumerable<KeyValuePair<string, TValue>> tags) =>
        string.Join(' ', tags.Select(tag => $"{tag.Key}={ValueOf(tag.Value)}"));

    private static string ValueOf(object? value) =>
        value is IEnumerable values and not string
            ? string.Join(',', values.Cast<object?>())
            : $"{value}";
}
