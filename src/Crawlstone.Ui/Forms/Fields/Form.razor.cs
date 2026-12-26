using System.Reflection;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Focus;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Forms.Fields;

/// <summary>
/// A form that submits once: another submit does nothing while one runs or before the browser showed its outcome.
/// With a <see cref="Model"/> it submits only what the model's registered validator accepts.
/// A submit button may stand outside it and name it by <c>form</c>.
/// Further attributes, such as <c>id</c> or <c>aria-label</c>, land on the form element.
/// </summary>
public partial class Form
{
    private const BindingFlags AnyCase = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;

    private readonly ActionGate _gate;

    private ElementReference _form;

    private EditContext? _context;

    private IValidator? _validator;

    // What the server refused, beside what the validator finds
    private ValidationMessageStore? _refusals;

    private bool _focusInvalid;

    public Form() => _gate = new ActionGate(StateHasChanged);

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// What the fields are bound to; its validator is the <c>IValidator</c> registered for its type.
    /// </summary>
    [Parameter]
    public object? Model { get; set; }

    /// <summary>
    /// What the form does; its task lasts as long as the action does.
    /// </summary>
    [Parameter, EditorRequired]
    public EventCallback<EventArgs> OnSubmit { get; set; }

    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private FocusModule Focus => field ??= new(JS);

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(Model, _context?.Model)) return;

        (_context, _validator, _refusals) = (null, null, null);
        if (Model is not null) Bind(Model);
    }

    // Throws where no validator is registered: a form would take anything then
    private void Bind(object model)
    {
        var validator = typeof(IValidator<>).MakeGenericType(model.GetType());

        _validator = (IValidator)Services.GetRequiredService(validator);
        _context = new EditContext(model);
        _refusals = new ValidationMessageStore(_context);
        _context.OnFieldChanged += HandleFieldChanged;
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs change)
    {
        _refusals?.Clear(change.FieldIdentifier);
        _context?.NotifyValidationStateChanged();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _gate.RenderShown();
        if (!_focusInvalid) return;

        _focusInvalid = false;
        await Focus.FocusInvalidAsync(_form);
    }

    /// <summary>
    /// Shows the server's refusals under the fields they name, matched in any casing.
    /// False, showing none of them, when one is not a property of the model.
    /// </summary>
    public bool Show(IReadOnlyDictionary<string, string[]> problems)
    {
        if (_context is null || _refusals is null) return false;

        var model = _context.Model.GetType();
        var fields = problems
            .Select(problem => (Property: model.GetProperty(problem.Key, AnyCase), Messages: problem.Value))
            .ToList();

        if (fields.Any(field => field.Property is null)) return false;

        foreach (var (property, messages) in fields)
        {
            _refusals.Add(_context.Field(property!.Name), messages);
        }

        ShowInvalid();
        return true;
    }

    private Task SubmitAsync(EventArgs args) =>
        _gate.RunAsync(async () =>
        {
            if (await IsValidAsync()) await OnSubmit.InvokeAsync(args);
        });

    private async Task<bool> IsValidAsync()
    {
        if (_context is null) return true;

        _refusals?.Clear();
        if (await _context.ValidateAsync()) return true;

        ShowInvalid();
        return false;
    }

    private void ShowInvalid()
    {
        _focusInvalid = true;
        _context?.NotifyValidationStateChanged();
        StateHasChanged();
    }

    public ValueTask DisposeAsync()
    {
        _gate.Dispose();
        return Focus.DisposeAsync();
    }
}
