using System.Globalization;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// One field of a refused <c>/v2</c> request.
/// </summary>
/// <param name="Path">
/// The way to the field, by the names the caller sent and the indexes in lists, as <c>["formats", 1, "quality"]</c>.
/// </param>
/// <param name="Message">Why the field is refused.</param>
public sealed record CompatErrorDetail(IReadOnlyList<object> Path, string Message)
{
    /// <summary>
    /// The detail of a field written as <c>formats[1].quality</c>.
    /// </summary>
    public static CompatErrorDetail Of(string field, string message)
    {
        var steps = field
            .Split(['.', '['], StringSplitOptions.RemoveEmptyEntries)
            .Select(StepOf);

        return new CompatErrorDetail([.. steps], message);
    }

    private static object StepOf(string step) =>
        step.EndsWith(']') && int.TryParse(step[..^1], CultureInfo.InvariantCulture, out var index)
            ? index
            : step;
}
