using FluentValidation;

namespace Crawlstone.Ui.Tests.Forms.Support;

// The model a form validates in the tests of the EditContext path
public sealed class SampleForm
{
    public string? Company { get; set; }

    public string? Email { get; set; }
}

public sealed class SampleFormValidator : AbstractValidator<SampleForm>
{
    public const string InvalidEmailMessage = "Enter an email address like office@example.at.";

    public SampleFormValidator() =>
        RuleFor(form => form.Email)
            .EmailAddress()
            .WithMessage(InvalidEmailMessage);
}
