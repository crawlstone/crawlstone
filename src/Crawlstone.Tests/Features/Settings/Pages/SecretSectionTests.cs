using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Ui.Foundations.Buttons;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Features.Settings.Pages;

// What the section does with the dialog that keeps a new secret; its own rules are tested in Components/Secrets
public class SecretSectionTests : ComponentTestBase
{
    private readonly FakeTimeProvider _time = new();

    private readonly StubRotation _rotation = new();

    public SecretSectionTests() => Services.AddSingleton<TimeProvider>(_time);

    [Fact]
    public async Task Given_Two_Confirmations_It_Rotates_Once_And_Shows_The_Secret()
    {
        // Arrange
        var cut = RenderSection();
        await AskAsync(cut);
        var confirm = ConfirmOf(cut);

        // Act
        var first = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));
        var second = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));
        _rotation.Rotations[0].SetResult("fake-new-secret");
        await Task.WhenAll(first, second);

        // Assert
        _rotation.Rotations.Should().ContainSingle();
        cut.Find(".new-secret-value").TextContent.Should().Contain("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_Cancelled_Question_A_Late_Confirmation_Rotates_Nothing()
    {
        // Arrange
        var cut = RenderSection();
        await AskAsync(cut);
        var confirm = ConfirmOf(cut);
        await cut.Find("dialog[data-state=open] .dialog-footer button").ClickAsync(new MouseEventArgs { Detail = 1 });

        // Act
        await cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));

        // Assert
        _rotation.Rotations.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_News_Too_Fresh_To_Have_Been_Read_The_Rotation_Goes_With_The_Revision_Before()
    {
        // Arrange
        var cut = RenderSection();
        cut.Render(parameters => parameters.Add(section => section.State, StateAt(2)));
        await AskAsync(cut);

        // Act
        var rotating = cut.Find(".setting-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });
        _rotation.Rotations[0].SetResult(null);
        await rotating;

        // Assert
        _rotation.Revisions.Should().Equal(1);
        cut.Find(".secret-failure").TextContent.Should().Contain("nothing was rotated");
    }

    [Fact]
    public async Task Given_A_New_Secret_Somebody_Replaced_The_Dialog_Says_So()
    {
        // Arrange
        var cut = RenderSection();
        await AskAsync(cut);
        var rotating = cut.Find(".setting-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });
        _rotation.Rotations[0].SetResult("fake-new-secret");
        await rotating;

        // Act
        cut.Render(parameters => parameters.Add(section => section.State, StateAt(3)));

        // Assert
        cut.FindComponent<SecretDialog>().Instance.Replaced.Should().StartWith("Max Moser changed the secret again");
    }

    private static SectionState StateAt(int revision)
    {
        var state = StubSettingsEditor.StateAt(revision);
        return state with { Settings = [state.Settings[1]] };
    }

    private IRenderedComponent<SecretSection> RenderSection() =>
        Render<SecretSection>(parameters => parameters
            .Add(section => section.State, StateAt(1))
            .Add(section => section.Rotation, _rotation)
            .Add(section => section.By, new Caller(CallerKind.User, null, "Anna Gruber")));

    private static Task AskAsync(IRenderedComponent<SecretSection> cut) =>
        cut.Find(".secret-line button").ClickAsync(new MouseEventArgs { Detail = 1 });

    private static EventCallback<MouseEventArgs> ConfirmOf(
        IRenderedComponent<SecretSection> cut) =>
        cut
            .FindComponents<Button>()
            .Single(button => button.Instance.Class == "setting-confirm")
            .Instance.OnClick;
}
