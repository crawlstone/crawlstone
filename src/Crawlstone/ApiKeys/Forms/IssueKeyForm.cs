using Crawlstone.ApiKeys.Formats;
using Crawlstone.Engine.Features.ApiKeys;
using FluentValidation;

namespace Crawlstone.ApiKeys.Forms;

/// <summary>What the dialog for a new key asks, the limit as typed.</summary>
internal sealed class IssueKeyForm
{
    public string? Name { get; set; }

    public string? RequestsPerMinute { get; set; }

    public IssueApiKey Entered() => new(Name ?? "", KeyLimit.Parse(RequestsPerMinute));
}

internal sealed class IssueKeyFormValidator : AbstractValidator<IssueKeyForm>
{
    public IssueKeyFormValidator()
    {
        RuleFor(form => form.Name).KeyName();
        RuleFor(form => form.RequestsPerMinute).TypedKeyLimit();
    }
}
