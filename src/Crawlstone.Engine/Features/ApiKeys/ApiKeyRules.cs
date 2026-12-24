using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>What a key's fields may hold; a broken rule is an `invalid_request` that names its field.</summary>
public static class ApiKeyRules
{
    public const int MaxNameLength = 100;

    public const int MaxRequestsPerMinute = 100_000;

    public static readonly TimeSpan MaxGrace = TimeSpan.FromDays(30);

    public static void Check(IssueApiKey request, DateTimeOffset now) =>
        Refuse(
            ("name", NameProblemOf(request.Name)),
            ("requestsPerMinute", LimitProblemOf(request.RequestsPerMinute)),
            ("expiresAt", request.ExpiresAt <= now ? "The end must be in the future." : null)
        );

    public static void CheckName(string name) => Refuse(("name", NameProblemOf(name)));

    public static void CheckLimit(int? limit) => Refuse(("requestsPerMinute", LimitProblemOf(limit)));

    public static void CheckGrace(TimeSpan grace) =>
        Refuse(("grace", IsGrace(grace) ? null : $"The old key can stay valid for up to {MaxGrace.Days} days."));

    public static CrawlstoneException NameTaken() => Refusal([("name", "Another key has this name already.")]);

    private static void Refuse(params (string Field, string? Problem)[] checks)
    {
        var broken = checks
            .Where(check => check.Problem is not null)
            .Select(check => (check.Field, check.Problem!))
            .ToList();

        if (broken.Count > 0) throw Refusal(broken);
    }

    private static CrawlstoneException Refusal(IReadOnlyList<(string Field, string Problem)> broken) =>
        new(new CrawlstoneError(ErrorCode.InvalidRequest, broken[0].Problem)
        {
            Details = broken.ToDictionary(rule => rule.Field, rule => new[] { rule.Problem })
        });

    private static string? NameProblemOf(string name) =>
        name.Length switch
        {
            0 => "The key needs a name.",
            > MaxNameLength => $"The name can have up to {MaxNameLength} characters.",
            _ => null
        };

    private static string? LimitProblemOf(int? limit) =>
        limit is < 1 or > MaxRequestsPerMinute
            ? $"The limit must be between 1 and {MaxRequestsPerMinute} requests per minute."
            : null;

    private static bool IsGrace(TimeSpan grace) => grace >= TimeSpan.Zero && grace <= MaxGrace;
}
