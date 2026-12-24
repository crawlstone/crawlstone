using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Ui.Tests.Testing.Components;

// Another component around a part, as a wrapper that loads or decides something first would be
public sealed class PartWrapper : ComponentBase
{
    private bool _shown;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public WrapperRendering Rendering { get; set; }

    // What the wrapper waits for before it shows its content; held by the test, which releases it in Act
    [Parameter]
    public Task Loading { get; set; } = Task.CompletedTask;

    [Parameter]
    public Action? Created { get; set; }

    // Raised once the load is done, the usual way a child tells its page
    [Parameter]
    public EventCallback Loaded { get; set; }

    // Hands the wrapper to the test, which shows its content as a click on the page would
    [Parameter]
    public Action<PartWrapper>? Registered { get; set; }

    public void Show()
    {
        _shown = true;
        StateHasChanged();
    }

    protected override async Task OnInitializedAsync()
    {
        Created?.Invoke();
        Registered?.Invoke(this);
        _shown = Rendering == WrapperRendering.AtOnce;
        if (Rendering != WrapperRendering.AfterLoading) return;

        await Loading;
        _shown = true;
        await Loaded.InvokeAsync();
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender && Rendering == WrapperRendering.AfterFirstRender) Show();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (_shown) builder.AddContent(0, ChildContent);
    }
}
