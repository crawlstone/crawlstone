using FluentValidation;

namespace Crawlstone.Engine.ApiKeys.Requests;

/// <summary>
/// What a member picks for a new secret.
/// </summary>
/// <param name="Grace">How long the old secret keeps working.</param>
public sealed record RotateApiKey(TimeSpan Grace);

public sealed class RotateApiKeyValidator : AbstractValidator<RotateApiKey>
{
    public RotateApiKeyValidator()
    {
        RuleFor(request => request.Grace)
            .InclusiveBetween(TimeSpan.Zero, ApiKeyRules.MaxGrace)
            .WithMessage($"The old key can stay valid for up to {ApiKeyRules.MaxGrace.Days} days.");
    }
}
