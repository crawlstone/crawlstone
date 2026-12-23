using Bogus;

namespace Crawlstone.Tests.Components.Ui.Forms.Support;

public class FormsTestData(Faker faker)
{
    // Two disjoint halves, so a changed value never repeats the one the control started with
    private static readonly string[] CompanyNames = ["Gruber Tischlerei GmbH", "Huber Bau KG", "Wagner Elektro OG"];

    private static readonly string[] UpdatedCompanyNames = ["Pichler Gartenbau", "Steiner Druck GmbH", "Moser Optik"];

    private static readonly string[] Domains = ["gruber.at", "huber-bau.at", "wagner-elektro.at", "pichler.at"];

    private static readonly string[] Placeholders = ["Tischlerei Muster GmbH", "Company as on the invoice"];

    private static readonly string[] FieldLabels =
    [
        "Company name",
        "Contact email",
        "Note",
        "Key name"
    ];

    private static readonly string[] FieldDescriptions =
    [
        "Shown in the request log.",
        "Alerts go to this address.",
        "Shown to everyone in the group."
    ];

    private static readonly string[] FieldErrors =
    [
        "Enter the company name.",
        "Choose a limit.",
        "Enter a note."
    ];

    private static readonly string[] ValidatorMessagePool =
    [
        "The name is too long.",
        "The name holds a control character.",
        "The name is already taken."
    ];

    private static readonly string[] ClassNames =
    [
        "key-field",
        "settings-field",
        "wide-field"
    ];

    private static readonly string[] FieldNames =
    [
        "company",
        "email",
        "note",
        "key"
    ];

    public TestValue<string> CompanyName { get; } =
        new TestValue<string>(faker.PickRandom(CompanyNames))
            .SetUpdated(faker.PickRandom(UpdatedCompanyNames));

    public TestValue<string> Email { get; } =
        new TestValue<string>($"office@{faker.PickRandom(Domains)}")
            .SetInvalid($"office.{faker.PickRandom(Domains)}");

    public string Placeholder { get; } = faker.PickRandom(Placeholders);

    public string FieldLabel { get; } = faker.PickRandom(FieldLabels);

    public string FieldDescription { get; } = faker.PickRandom(FieldDescriptions);

    public string FieldError { get; } = faker.PickRandom(FieldErrors);

    // Two different messages, as a validator gives for a value that breaks two rules
    public string[] ValidatorMessages { get; } = [.. faker.PickRandom(ValidatorMessagePool, 2)];

    public string ControlId { get; } = $"field-{faker.Random.AlphaNumeric(6)}";

    public string LabelId { get; } = $"label-{faker.Random.AlphaNumeric(6)}";

    public string DescriptionId { get; } = $"description-{faker.Random.AlphaNumeric(6)}";

    public string OwnControlId { get; } = $"control-{faker.Random.AlphaNumeric(6)}";

    public string ClassName { get; } = faker.PickRandom(ClassNames);

    public string FieldName { get; } = faker.PickRandom(FieldNames);

    private static readonly string[] Notes =
    [
        "Please deliver to the side entrance.\nThe main door is closed on Mondays.",
        "Leave the letters with the front desk.\nAsk for the office manager.",
        "Ring twice.\nThe letterbox is next to the garage."
    ];

    private static readonly string[] ChoiceLabels = ["Send me a copy", "Print in color", "Add a return envelope"];

    private static readonly string[] DistrictPlaceholders = ["Choose a district", "Choose the delivery district"];

    private static readonly District[] ViennaDistricts =
    [
        new(1, "Innere Stadt"),
        new(2, "Leopoldstadt"),
        new(3, "Landstraße"),
        new(4, "Wieden"),
        new(5, "Margareten"),
        new(6, "Mariahilf"),
        new(7, "Neubau"),
        new(8, "Josefstadt"),
        new(9, "Alsergrund"),
        new(10, "Favoriten"),
        new(11, "Simmering"),
        new(12, "Meidling"),
        new(13, "Hietzing"),
        new(14, "Penzing"),
        new(15, "Rudolfsheim-Fünfhaus"),
        new(16, "Ottakring"),
        new(17, "Hernals"),
        new(18, "Währing"),
        new(19, "Döbling"),
        new(20, "Brigittenau"),
        new(21, "Floridsdorf"),
        new(22, "Donaustadt"),
        new(23, "Liesing")
    ];

    public string Note { get; } = faker.PickRandom(Notes);

    public string ChoiceLabel { get; } = faker.PickRandom(ChoiceLabels);

    public string GroupLabel { get; } = faker.PickRandom(FieldLabels);

    public IReadOnlyList<District> Districts { get; } = ViennaDistricts;

    public string DistrictPlaceholder { get; } = faker.PickRandom(DistrictPlaceholders);

    // The inner districts and the outer ones, so a change always picks another district
    public TestValue<District> District { get; } =
        new TestValue<District>(faker.PickRandom(ViennaDistricts[..11]))
            .SetUpdated(faker.PickRandom(ViennaDistricts[11..]));

    public TestValue<Postage> Postage { get; } =
        new TestValue<Postage>(Support.Postage.Standard)
            .SetUpdated(faker.PickRandom(Support.Postage.Priority, Support.Postage.Registered));

    public int Rows { get; } = faker.Random.Int(3, 8);
}
