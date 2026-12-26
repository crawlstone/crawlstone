using FluentValidation;

namespace Crawlstone.Engine.ApiKeys.Requests;

/// <summary>
/// What a member fills in for a new key.
/// </summary>
/// <param name="Name">The name of the key.</param>
/// <param name="RequestsPerMinute">The key's own limit, <c>null</c> where the setting applies.</param>
/// <param name="ExpiresAt">When the key ends, <c>null</c> when it works until revoked.</param>
public sealed record IssueApiKey(string Name, int? RequestsPerMinute = null, DateTimeOffset? ExpiresAt = null);

public sealed class IssueApiKeyValidator : AbstractValidator<IssueApiKey>
{
    private const string Moment = "now";

    public IssueApiKeyValidator()
    {
        RuleFor(request => request.Name).KeyName();

        RuleFor(request => request.RequestsPerMinute)
            .InclusiveBetween(1, ApiKeyRules.MaxRequestsPerMinute)
            .WithMessage("The limit must be between {From} and {To} requests per minute.");

        RuleFor(request => request.ExpiresAt)
            .Must((_, end, context) =>
            {
                // Read first, so that a missing moment throws even for a key without an end
                var now = (DateTimeOffset)context.RootContextData[Moment];

                return end is null || end > now;
            })
            .WithMessage("The end must be in the future.");
    }

    /// <summary>
    /// The request as of <paramref name="now"/>, which its end must lie after; validating without one throws.
    /// </summary>
    public static ValidationContext<IssueApiKey> AsOf(IssueApiKey request, DateTimeOffset now)
    {
        var context = new ValidationContext<IssueApiKey>(request);
        context.RootContextData[Moment] = now;

        return context;
    }
}
