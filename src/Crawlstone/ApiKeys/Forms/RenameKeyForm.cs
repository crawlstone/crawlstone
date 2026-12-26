using Crawlstone.Engine.ApiKeys.Requests;
using FluentValidation;

namespace Crawlstone.ApiKeys.Forms;

// What the dialog for a key's new name asks
internal sealed class RenameKeyForm
{
    public string? Name { get; set; }
}

internal sealed class RenameKeyFormValidator : AbstractValidator<RenameKeyForm>
{
    public RenameKeyFormValidator() => RuleFor(form => form.Name).KeyName();
}
