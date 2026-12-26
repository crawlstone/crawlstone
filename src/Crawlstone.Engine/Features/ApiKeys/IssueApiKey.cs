using FluentValidation;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// What a member fills in for a new key.
/// </summary>
/// <param name="Name">The name of the key.</param>
/// <param name="RequestsPerMinute">The key's own limit, <c>null</c> where the setting applies.</param>
/// <param name="ExpiresAt">When the key ends, <c>null</c> when it works until revoked.</param>
public sealed record IssueApiKey(string Name, int? RequestsPerMinute = null, DateTimeOffset? ExpiresAt = null);

public sealed class IssueApiKeyValidator : AbstractValidator<IssueApiKey>
{
    public IssueApiKeyValidator(DateTimeOffset now)
    {
        RuleFor(request => request.Name).KeyName();

        RuleFor(request => request.RequestsPerMinute)
            .InclusiveBetween(1, ApiKeyRules.MaxRequestsPerMinute)
            .WithMessage("The limit must be between {From} and {To} requests per minute.");

        RuleFor(request => request.ExpiresAt)
            .GreaterThan(now)
            .WithMessage("The end must be in the future.");
    }
}
