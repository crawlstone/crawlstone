using Crawlstone.Engine.Features.ApiKeys;
using FluentValidation;

namespace Crawlstone.ApiKeys.Forms;

/// <summary>What the dialog for a key's new name asks.</summary>
internal sealed class RenameKeyForm
{
    public string? Name { get; set; }
}

internal sealed class RenameKeyFormValidator : AbstractValidator<RenameKeyForm>
{
    public RenameKeyFormValidator() => RuleFor(form => form.Name).KeyName();
}
