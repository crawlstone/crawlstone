using AngleSharp.Dom;
using Crawlstone.Common.Secrets;
using Crawlstone.Components.Secrets;
using Crawlstone.Ui.Foundations.Buttons;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Secrets.Support;

// The dialog and the lock as a page holds them, with one keeper for both and a question that is open
public abstract class SecretTestBase : ComponentTestBase
{
    protected const string Secret = "fake-secret-for-tests-only";

    protected const string Stored = "I have stored it";

    private readonly FakeTimeProvider _time = new();

    protected SecretTestBase() => Services.AddSingleton<TimeProvider>(_time);

    protected SecretKeeper Keeper => field ??= new(JSInterop.JSRuntime);

    protected NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    protected int Cancels { get; private set; }

    protected int Closes { get; private set; }

    protected IRenderedComponent<SecretDialog> RenderDialog() =>
        Render<SecretDialog>(parameters => parameters
            .Add(dialog => dialog.Asking, true)
            .Add(dialog => dialog.Keeper, Keeper)
            .Add(dialog => dialog.QuestionTitle, "Make a new secret?")
            .Add(dialog => dialog.Question, Text("The old one stops."))
            .Add(dialog => dialog.Title, "New secret")
            .Add(dialog => dialog.Description, "It isn't shown again.")
            .Add(dialog => dialog.Label, "The new secret")
            .Add(dialog => dialog.Hooks, "sample other")
            .Add(dialog => dialog.OnCancel, () => Cancels++)
            .Add(dialog => dialog.OnClosed, () => Closes++));

    protected async Task<IRenderedComponent<SecretDialog>> RenderSecretAsync()
    {
        var cut = RenderDialog();
        await cut.InvokeAsync(() => Keeper.MakeAsync(() => Task.FromResult<string?>(Secret)));
        cut.Render(parameters => parameters.Add(dialog => dialog.Asking, false));

        return cut;
    }

    protected static void Replace(IRenderedComponent<SecretDialog> cut) =>
        cut.Render(parameters => parameters.Add(dialog => dialog.Replaced, "Ben Moser changed it meanwhile."));

    // As long as the note needs to be read, after which a click is meant
    protected Task ReadAsync(IRenderedComponent<SecretDialog> cut) =>
        cut.InvokeAsync(() => _time.Advance(SecretDialog.ReadingTime));

    protected static bool IsOpen(IRenderedComponent<SecretDialog> cut) =>
        cut.Find("dialog").GetAttribute("data-state") == "open";

    // The browser's event after it closed the dialog, as on a second Escape
    protected static Task CloseAsync(IRenderedComponent<SecretDialog> cut) =>
        cut.InvokeAsync(() => cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty));

    protected static IElement Button(IRenderedComponent<SecretDialog> cut, string text) =>
        cut.FindAll("button").First(button => button.TextContent.Trim() == text);

    protected static Task ClickAsync(IRenderedComponent<SecretDialog> cut, string text) =>
        cut.InvokeAsync(() => Button(cut, text).ClickAsync(new MouseEventArgs { Detail = 1 }));

    // A click the browser sent before it showed that the button is off
    protected static Task ClickLateAsync(IRenderedComponent<SecretDialog> cut, string text)
    {
        var button = cut.FindComponents<Button>().Single(button => button.Find("button").TextContent.Trim() == text);
        return cut.InvokeAsync(() => button.Instance.OnClick.InvokeAsync(new MouseEventArgs()));
    }
}
