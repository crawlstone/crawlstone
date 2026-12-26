using FluentValidation;

namespace Crawlstone.Security.Forms;

// What turning the second factor on or off asks, the password only of who has one
internal sealed class SecondFactorForm
{
    public string? Code { get; set; }

    public string? Password { get; set; }
}

internal sealed class SecondFactorFormValidator : AbstractValidator<SecondFactorForm>
{
    public SecondFactorFormValidator() =>
        RuleFor(form => form.Code)
            .NotEmpty()
            .WithMessage("Enter the code.");
}
