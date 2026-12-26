using FluentValidation;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>What a member fills in for a new key; `ApiKeyIssued` says what the empty fields mean.</summary>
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
