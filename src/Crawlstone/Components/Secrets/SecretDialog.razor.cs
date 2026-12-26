using Crawlstone.Common.Secrets;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Secrets;

/// <summary>
/// Asks the question whose answer makes a secret, then shows the secret in the same place, once. It stays until the
/// secret was put away as <see cref="SecretKeeper"/> allows: a dismissal says what to do first, and a second Escape,
/// which closes any dialog, opens it again. The page beside it holds a <see cref="SecretLock"/> with the same keeper.
/// </summary>
public sealed partial class SecretDialog : IDisposable
{
    /// <summary>How long news stands on screen before a click counts as given on it.</summary>
    public static readonly TimeSpan ReadingTime = TimeSpan.FromSeconds(1);

    private OneTimeSecret? _secret;

    // BrowserLine is only there with a circuit, so it is looked up instead of injected
    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Parameter, EditorRequired]
    public SecretKeeper Keeper { get; set; } = null!;

    /// <summary>The question is open; <see cref="OnCancel"/> asks the page to turn it false.</summary>
    [Parameter]
    public bool Asking { get; set; }

    /// <summary>Raised when the question is dismissed, never while its change runs.</summary>
    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public string QuestionTitle { get; set; } = "";

    [Parameter]
    public string? QuestionDescription { get; set; }

    [Parameter]
    public RenderFragment? Question { get; set; }

    [Parameter]
    public RenderFragment? QuestionActions { get; set; }

    /// <summary>The title once the secret shows.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>One sentence that says the secret shows only now.</summary>
    [Parameter, EditorRequired]
    public string? Description { get; set; }

    /// <summary>What a sentence calls it, such as "key".</summary>
    [Parameter]
    public string Noun { get; set; } = "secret";

    /// <summary>The accessible name of the text to copy, such as "The new API key".</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>Who ended the secret while it was on screen, in a sentence, or null while it counts.</summary>
    [Parameter]
    public string? Replaced { get; set; }

    /// <summary>More names for the parts, separated by spaces: "key" adds `key-value`, `key-held` and so on.</summary>
    [Parameter]
    public string? Hooks { get; set; }

    /// <summary>What else to know about the secret, below it.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Raised once the dialog has closed for good, where a page moves focus on.</summary>
    [Parameter]
    public EventCallback OnClosed { get; set; }

    // What the browser has shown of a secret that somebody replaced
    private RenderWatch<string?> Note => field ??= new(Services, _ => Keeper.ReplacementShown(), ReadingTime);

    private string? ShownDescription =>
        (ShowsSecret, Keeper.IsReplaced) switch
        {
            (false, _) => QuestionDescription,
            (true, false) => Description,
            (true, true) => $"Somebody changed this {Noun} meanwhile, so don't store it."
        };

    private bool IsOpen => Asking || Keeper.IsShowing;

    // Kept until the browser has closed the dialog, or the question would flash up again
    private bool ShowsSecret => Keeper.IsShowing || (Keeper.Secret is not null && !Asking);

    protected override void OnInitialized() => Keeper.Changed += Refresh;

    protected override void OnParametersSet() => Keeper.Replaced(Replaced is not null);

    protected override void OnAfterRender(bool firstRender) => Note.RenderShown();

    // A browser closes any dialog on a second Escape: what neither goes away nor is cancelled by it opens again
    private Task ClosedByBrowserAsync()
    {
        if (!Keeper.IsShowing && !Keeper.IsUnderWay) return OnCancel.InvokeAsync();

        if (Keeper.IsReplaced) Keeper.PutAway();
        return Task.CompletedTask;
    }

    private Task ClosedAsync()
    {
        if (IsOpen) return Task.CompletedTask;

        Keeper.Forget();
        return OnClosed.InvokeAsync();
    }

    // Opened again, the browser would put the focus on the first control instead
    private Task FocusCopyAsync() => _secret?.FocusAsync().AsTask() ?? Task.CompletedTask;

    private void Refresh() => _ = InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        Note.Dispose();
        Keeper.Changed -= Refresh;
    }
}
