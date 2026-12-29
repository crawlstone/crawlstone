using Crawlstone.Ui.Forms.Fields;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Tests.Forms.Support;
using Microsoft.AspNetCore.Components.Forms;

namespace Crawlstone.Ui.Tests.Forms.Fields;

public class FormFieldTests : FormsTestBase
{
    [Fact]
    public void Renders_A_Label_That_Names_The_Control()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .AddChildContent<Input>());

        // Assert
        cut.Find("label").TextContent.Trim().Should().Be(Forms.FieldLabel);
        cut.Find("label").GetAttribute("for").Should().Be(cut.Find("input").Id);
        cut.Find("input").HasAttribute("aria-describedby").Should().BeFalse();
        cut.Find("input").HasAttribute("aria-invalid").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Description_The_Control_Is_Described_By_It()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Description, Forms.FieldDescription)
            .AddChildContent<Input>());

        // Assert
        cut.Find(".form-field-description").TextContent.Should().Be(Forms.FieldDescription);
        cut.Find("input").GetAttribute("aria-describedby").Should().Be(cut.Find(".form-field-description").Id);
    }

    [Fact]
    public void Given_A_Unit_The_Control_Is_Described_By_It_First()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Unit, "ms")
            .Add(formField => formField.Description, Forms.FieldDescription)
            .AddChildContent<Input>());

        // Assert
        var described = cut.Find("input").GetAttribute("aria-describedby");
        cut.Find(".form-field-control .form-field-unit").TextContent.Should().Be("ms");
        described.Should().Be($"{cut.Find(".form-field-unit").Id} {cut.Find(".form-field-description").Id}");
    }

    [Fact]
    public void Given_A_Mark_It_Stands_Beside_The_Label_And_Describes_The_Control()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Mark, "Configured")
            .AddChildContent<Input>());

        // Assert
        cut.Find("label").TextContent.Trim().Should().Be(Forms.FieldLabel);
        cut.Find(".form-field-head .form-field-mark").TextContent.Should().Be("Configured");
        cut.Find("input").GetAttribute("aria-describedby").Should().Be(cut.Find(".form-field-mark").Id);
    }

    [Fact]
    public void Given_An_Error_It_Alerts_It_And_Marks_The_Control_Invalid()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Error, Forms.FieldError)
            .AddChildContent<Input>());

        // Assert
        cut.Find(".form-field-error").TextContent.Trim().Should().Be(Forms.FieldError);
        cut.Find(".form-field-error").GetAttribute("role").Should().Be("alert");
        cut.Find(".form-field").GetAttribute("data-invalid").Should().Be("true");
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find("input").GetAttribute("aria-describedby").Should().Be(cut.Find(".form-field-error").Id);
    }

    [Fact]
    public void Given_A_Description_And_An_Error_The_Control_Is_Described_By_Both_In_That_Order()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Description, Forms.FieldDescription)
            .Add(formField => formField.Error, Forms.FieldError)
            .AddChildContent<Input>());

        // Assert
        cut.Find("input").GetAttribute("aria-describedby").Should().Be(
            $"{cut.Find(".form-field-description").Id} {cut.Find(".form-field-error").Id}");
    }

    [Fact]
    public void Given_No_Error_It_Renders_No_Error()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .AddChildContent<Input>());

        // Assert
        cut.FindAll(".form-field-error").Should().BeEmpty();
        cut.Find(".form-field").HasAttribute("data-invalid").Should().BeFalse();
    }

    [Fact]
    public void Given_Required_The_Label_Is_Marked_And_The_Control_Required()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Required, true)
            .AddChildContent<Input>());

        // Assert
        cut.Find(".form-field-required").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find("input").HasAttribute("required").Should().BeTrue();
    }

    [Fact]
    public void Given_Disabled_The_Control_Is_Disabled()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Disabled, true)
            .AddChildContent<Input>());

        // Assert
        cut.Find(".form-field").GetAttribute("data-disabled").Should().Be("true");
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_An_Id_The_Control_Takes_It()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Id, Forms.ControlId)
            .AddChildContent<Input>());

        // Assert
        cut.Find("input").Id.Should().Be(Forms.ControlId);
        cut.Find("label").GetAttribute("for").Should().Be(Forms.ControlId);
    }

    [Fact]
    public async Task Given_An_EditContext_It_Shows_The_Fields_Messages()
    {
        // Arrange
        var form = new SampleForm();
        var editContext = new EditContext(form);
        var messages = new ValidationMessageStore(editContext);

        var cut = Render<FormField>(field => field
            .AddCascadingValue(editContext)
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.For, () => form.Company)
            .AddChildContent<Input>());

        // Act
        await cut.InvokeAsync(() =>
        {
            messages.Add(editContext.Field(nameof(SampleForm.Company)), Forms.ValidatorMessages[0]);
            editContext.NotifyValidationStateChanged();
        });

        // Assert
        cut.Find(".form-field-error").TextContent.Trim().Should().Be(Forms.ValidatorMessages[0]);
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public async Task Given_An_EditContext_It_Shows_No_Message_Of_Another_Field()
    {
        // Arrange
        var form = new SampleForm();
        var editContext = new EditContext(form);
        var messages = new ValidationMessageStore(editContext);

        var cut = Render<FormField>(field => field
            .AddCascadingValue(editContext)
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.For, () => form.Company)
            .AddChildContent<Input>());

        // Act
        await cut.InvokeAsync(() =>
        {
            messages.Add(editContext.Field(nameof(SampleForm.Email)), Forms.ValidatorMessages[0]);
            editContext.NotifyValidationStateChanged();
        });

        // Assert
        cut.FindAll(".form-field-error").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Several_Messages_It_Lists_Each_After_The_Stated_Error()
    {
        // Arrange
        var form = new SampleForm();
        var editContext = new EditContext(form);
        var messages = new ValidationMessageStore(editContext);

        var cut = Render<FormField>(field => field
            .AddCascadingValue(editContext)
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Error, Forms.FieldError)
            .Add(formField => formField.For, () => form.Company)
            .AddChildContent<Input>());

        // Act
        await cut.InvokeAsync(() =>
        {
            messages.Add(editContext.Field(nameof(SampleForm.Company)), Forms.ValidatorMessages);
            editContext.NotifyValidationStateChanged();
        });

        // Assert
        cut.ErrorItems().Should().Equal([Forms.FieldError, .. Forms.ValidatorMessages]);
    }

    [Fact]
    public async Task Given_The_Messages_Are_Cleared_The_Error_Goes()
    {
        // Arrange
        var form = new SampleForm();
        var editContext = new EditContext(form);
        var messages = new ValidationMessageStore(editContext);

        var cut = Render<FormField>(field => field
            .AddCascadingValue(editContext)
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.For, () => form.Company)
            .AddChildContent<Input>());

        await cut.InvokeAsync(() =>
        {
            messages.Add(editContext.Field(nameof(SampleForm.Company)), Forms.ValidatorMessages[0]);
            editContext.NotifyValidationStateChanged();
        });

        // Act
        await cut.InvokeAsync(() =>
        {
            messages.Clear();
            editContext.NotifyValidationStateChanged();
        });

        // Assert
        cut.FindAll(".form-field-error").Should().BeEmpty();
        cut.Find("input").HasAttribute("aria-invalid").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Field()
    {
        // Act
        var cut = Render<FormField>(field => field
            .Add(formField => formField.Label, Forms.FieldLabel)
            .Add(formField => formField.Class, Forms.ClassName)
            .AddUnmatched("data-field", Forms.FieldName)
            .AddChildContent<Input>());

        // Assert
        cut.Find(".form-field").ClassList.Should().Equal("form-field", Forms.ClassName);
        cut.Find(".form-field").GetAttribute("data-field").Should().Be(Forms.FieldName);
    }
}
