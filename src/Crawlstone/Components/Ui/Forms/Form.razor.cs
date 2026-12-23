using Crawlstone.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Forms;

/// <summary>
/// A form whose submit runs once: another one, by a click, Enter or a double click, does nothing while it runs or
/// before the browser showed its outcome. A submit button may stand outside it and name it by <c>form</c>. Further
/// attributes, such as <c>id</c>, <c>novalidate</c> or <c>aria-label</c>, land on the form element.
/// </summary>
public partial class Form
{
    private readonly ActionGate _gate;

    public Form() => _gate = new ActionGate(StateHasChanged);

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>What the form does; its task lasts as long as the action does.</summary>
    [Parameter, EditorRequired]
    public EventCallback<EventArgs> OnSubmit { get; set; }

    protected override void OnAfterRender(bool firstRender) => _gate.RenderShown();

    private Task SubmitAsync(EventArgs args) => _gate.RunAsync(() => OnSubmit.InvokeAsync(args));

    public void Dispose() => _gate.Dispose();
}
