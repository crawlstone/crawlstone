using System.ComponentModel.DataAnnotations;

namespace Crawlstone.Tests.Components.Ui.Forms.Support;

// The model an EditContext validates in the tests of the EditContext path
public sealed class SampleForm
{
    public const string InvalidEmailMessage = "Enter an email address like office@example.at.";

    public string? Company { get; set; }

    [EmailAddress(ErrorMessage = InvalidEmailMessage)]
    public string? Email { get; set; }
}
