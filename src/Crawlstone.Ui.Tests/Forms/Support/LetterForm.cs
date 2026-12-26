namespace Crawlstone.Ui.Tests.Forms.Support;

// The model an EditContext validates in the tests of the EditContext path
public sealed class LetterForm
{
    public string? Company { get; set; }

    public string? Note { get; set; }

    public District? District { get; set; }

    public bool? Copy { get; set; }

    public bool Color { get; set; }

    public Postage Postage { get; set; }
}
