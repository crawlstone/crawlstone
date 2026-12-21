using Bogus;

namespace Flint.Tests.Components.Ui.Forms.Support;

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
}
