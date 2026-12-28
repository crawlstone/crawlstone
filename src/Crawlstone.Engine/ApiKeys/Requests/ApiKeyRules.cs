using Crawlstone.Engine.Infrastructure.Errors;
using FluentValidation;

namespace Crawlstone.Engine.ApiKeys.Requests;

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
}
