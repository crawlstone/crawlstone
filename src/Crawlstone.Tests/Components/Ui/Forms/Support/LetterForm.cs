using System.ComponentModel.DataAnnotations;

namespace Crawlstone.Tests.Components.Ui.Forms.Support;

// The model an EditContext validates in the tests of the EditContext path
public sealed class LetterForm
{
    public const string InvalidEmailMessage = "Enter an email address like office@example.at.";

    public string? Company { get; set; }

    [EmailAddress(ErrorMessage = InvalidEmailMessage)]
    public string? Email { get; set; }

    public string? Note { get; set; }

    public District? District { get; set; }

    public bool? Copy { get; set; }

    public bool Color { get; set; }

    public Postage Postage { get; set; }
}
