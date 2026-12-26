using Crawlstone.Ui.Forms.Fields;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Tests.Forms.Support;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Ui.Tests.Forms.Fields;

public class FormTests : FormsTestBase
{
    private int _submits;

    [Fact]
    public void Given_Attributes_And_A_Class_They_Land_On_The_Form_Around_Its_Content()
    {
        // Act
        var cut = Render<Form>(parameters => parameters
            .Add(form => form.Class, "key-form")
            .AddUnmatched("id", "issue-key")
            .AddUnmatched("novalidate", true)
            .AddChildContent("<input>"));

        // Assert
        cut.Find("form").ClassName.Should().Be("key-form");
        cut.Find("form").Id.Should().Be("issue-key");
        cut.Find("form").HasAttribute("novalidate").Should().BeTrue();
        cut.FindAll("form > input").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Submit_That_Runs_A_Second_One_Does_Nothing()
    {
        // Arrange
        var work = new TaskCompletionSource();
        var cut = RenderForm(work.Task);
        var first = cut.Find("form").SubmitAsync();

        // Act
        var second = cut.Find("form").SubmitAsync();

        // Assert
        _submits.Should().Be(1);
        await cut.InvokeAsync(work.SetResult);
        await Task.WhenAll(first, second);
    }

    [Fact]
    public async Task Given_An_Outcome_That_Was_Shown_The_Form_Submits_Again()
    {
        // Arrange
        var cut = RenderForm(Task.CompletedTask);
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _submits.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Model_A_Wrong_Value_Shows_Its_Message_And_Nothing_Is_Submitted()
    {
        // Arrange
        var cut = RenderValidated();
        await cut.Find("input").InputAsync(Forms.Email.Invalid);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _submits.Should().Be(0);
        cut.Find(".form-field-error").TextContent.Trim().Should().Be(SampleFormValidator.InvalidEmailMessage);
        JSInterop.VerifyInvoke("focusInvalid");
    }

    [Fact]
    public async Task Given_A_Model_A_Wrong_Value_Shows_Nothing_Before_The_Submit()
    {
        // Arrange
        var cut = RenderValidated();

        // Act
        await cut.Find("input").InputAsync(Forms.Email.Invalid);

        // Assert
        cut.FindAll(".form-field-error").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Message_It_Goes_As_Soon_As_The_Value_Is_Right()
    {
        // Arrange
        var cut = RenderValidated();
        await cut.Find("input").InputAsync(Forms.Email.Invalid);
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("input").InputAsync(Forms.Email.Default);

        // Assert
        cut.FindAll(".form-field-error").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Right_Value_The_Form_Submits()
    {
        // Arrange
        var cut = RenderValidated();
        await cut.Find("input").InputAsync(Forms.Email.Default);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _submits.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Refusal_It_Shows_Under_Its_Field_Until_The_Value_Changes()
    {
        // Arrange
        var cut = RenderValidated();

        // Act
        var shown = await cut.InvokeAsync(() => cut.Instance.Show(RefusalOf("email")));
        var refused = cut.Find(".form-field-error").TextContent.Trim();
        await cut.Find("input").InputAsync(Forms.Email.Default);

        // Assert
        shown.Should().BeTrue();
        refused.Should().Be(Forms.FieldError);
        cut.FindAll(".form-field-error").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Refusal_Of_A_Field_The_Model_Lacks_It_Is_Not_Shown()
    {
        // Arrange
        var cut = RenderValidated();

        // Act
        var shown = await cut.InvokeAsync(() => cut.Instance.Show(RefusalOf("expiresAt")));

        // Assert
        shown.Should().BeFalse();
        cut.FindAll(".form-field-error").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Another_Model_Old_Messages_Are_Gone_And_It_Is_Validated()
    {
        // Arrange
        var cut = RenderValidated();
        await cut.Find("input").InputAsync(Forms.Email.Invalid);
        await cut.Find("form").SubmitAsync();
        var other = new SampleForm { Email = Forms.Email.Invalid };

        // Act
        cut.Render(parameters => Bind(parameters, other));
        var left = cut.FindAll(".form-field-error").Count;
        await cut.Find("form").SubmitAsync();

        // Assert
        left.Should().Be(0);
        _submits.Should().Be(0);
        cut.Find(".form-field-error").TextContent.Trim().Should().Be(SampleFormValidator.InvalidEmailMessage);
    }

    [Fact]
    public void Given_A_Model_Without_A_Validator_It_Throws()
    {
        // Arrange
        var render = () => Render<Form>(parameters => parameters.Add(form => form.Model, new LetterForm()));

        // Act & Assert
        render.Should().Throw<InvalidOperationException>();
    }

    private Dictionary<string, string[]> RefusalOf(string field) =>
        new()
        {
            [field] = [Forms.FieldError]
        };

    private IRenderedComponent<Form> RenderValidated()
    {
        Services.AddSingleton<IValidator<SampleForm>, SampleFormValidator>();

        return Render<Form>(parameters => Bind(parameters, new SampleForm()));
    }

    private void Bind(ComponentParameterCollectionBuilder<Form> parameters, SampleForm model) =>
        parameters
            .Add(form => form.Model, model)
            .Add(form => form.OnSubmit, () => { _submits++; })
            .AddChildContent<FormField>(field => field
                .Add(formField => formField.Label, Forms.FieldLabel)
                .Add(formField => formField.For, () => model.Email)
                .AddChildContent<Input>(input => input
                    .Add(email => email.ValueExpression, () => model.Email)
                    .Add(email => email.ValueChanged, value => model.Email = value)));

    private IRenderedComponent<Form> RenderForm(Task work) =>
        Render<Form>(parameters => parameters.Add(form => form.OnSubmit, () =>
        {
            _submits++;
            return work;
        }));
}
