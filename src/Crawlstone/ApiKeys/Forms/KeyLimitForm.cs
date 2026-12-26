using Crawlstone.ApiKeys.Formats;
using FluentValidation;

namespace Crawlstone.ApiKeys.Forms;

// What the dialog for a key's limit asks, as typed
internal sealed class KeyLimitForm
{
    public string? RequestsPerMinute { get; set; }
}

internal sealed class KeyLimitFormValidator : AbstractValidator<KeyLimitForm>
{
    public KeyLimitFormValidator() => RuleFor(form => form.RequestsPerMinute).TypedKeyLimit();
}
