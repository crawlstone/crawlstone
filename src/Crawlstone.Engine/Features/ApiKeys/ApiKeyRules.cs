using Crawlstone.Engine.Infrastructure.Errors;
using FluentValidation;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// What a key's fields may hold; a broken rule is an <c>invalid_request</c> that names its field.
/// </summary>
public static class ApiKeyRules
{
    public const int MaxNameLength = 100;

    public const int MaxRequestsPerMinute = 100_000;

    public static readonly TimeSpan MaxGrace = TimeSpan.FromDays(30);

    public static IRuleBuilderOptions<T, string?> KeyName<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .NotEmpty()
            .WithMessage("The key needs a name.")
            .MaximumLength(MaxNameLength)
            .WithMessage("The name can have up to {MaxLength} characters.");

    /// <summary>
    /// Refuses a grace that is negative or longer than <see cref="MaxGrace"/>.
    /// </summary>
    public static void CheckGrace(TimeSpan grace)
    {
        if (!IsGrace(grace)) throw Refusal("grace", $"The old key can stay valid for up to {MaxGrace.Days} days.");
    }

    public static CrawlstoneException NameTaken() => Refusal("name", "Another key has this name already.");

    private static CrawlstoneException Refusal(string field, string problem)
    {
        var details = new Dictionary<string, string[]>
        {
            [field] = [problem]
        };

        var refusal = new CrawlstoneError(ErrorCode.InvalidRequest, problem)
        {
            Details = details
        };

        return new CrawlstoneException(refusal);
    }

    private static bool IsGrace(TimeSpan grace) => grace >= TimeSpan.Zero && grace <= MaxGrace;
}
