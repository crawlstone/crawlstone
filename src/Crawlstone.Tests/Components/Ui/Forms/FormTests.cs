using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Components.Ui.Forms.Support;

namespace Crawlstone.Tests.Components.Ui.Forms;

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

    private IRenderedComponent<Form> RenderForm(Task work) =>
        Render<Form>(parameters => parameters.Add(form => form.OnSubmit, () =>
        {
            _submits++;
            return work;
        }));
}
