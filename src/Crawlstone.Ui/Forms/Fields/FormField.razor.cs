using System.Linq.Expressions;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Crawlstone.Ui.Forms.Fields;

/// <summary>
/// A label, one control, a description and an error, wired by id: the label names the control, the rest describe it.
/// </summary>
public partial class FormField : IDisposable
{
    private readonly string _ownId = ElementIds.Next("field");

    private string[] _errors = [];

    private EditContext? _listenedTo;

    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>
    /// One or two short sentences under the control that help to fill it in.
    /// </summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>
    /// What is wrong with the value and what to do; it marks the control invalid.
    /// </summary>
    [Parameter]
    public string? Error { get; set; }

    [Parameter]
    public bool Required { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Puts the control beside the label and its description, for a list of settings.
    /// </summary>
    [Parameter]
    public bool Split { get; set; }

    /// <summary>
    /// What the control's number counts ("ms"), shown after it and read with it.
    /// </summary>
    [Parameter]
    public string? Unit { get; set; }

    /// <summary>
    /// A word on the state of the value, such as whether there is one, beside the label and read with the control.
    /// </summary>
    [Parameter]
    public RenderFragment? Mark { get; set; }

    /// <summary>
    /// The control's id; a field makes its own by default.
    /// </summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>
    /// The model field whose messages the cascading EditContext's validation shows here.
    /// </summary>
    [Parameter]
    public Expression<Func<object?>>? For { get; set; }

    /// <summary>
    /// The control: an Input, Textarea, Select, Checkbox, Switch or RadioGroup.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [CascadingParameter]
    private EditContext? EditContext { get; set; }

    private string ControlId => Id ?? _ownId;

    private string LabelId => $"{ControlId}-label";

    private string DescriptionId => $"{ControlId}-description";

    private string UnitId => $"{ControlId}-unit";

    private string MarkId => $"{ControlId}-mark";

    private string ErrorId => $"{ControlId}-error";

    private bool IsInvalid => _errors.Length > 0;

    // The unit first, then the mark, the description and the error, the order a screen reader reads them in
    private string? DescribedBy
    {
        get
        {
            string?[] ids =
            [
                Unit is null ? null : UnitId,
                Mark is null ? null : MarkId,
                Description is null ? null : DescriptionId,
                IsInvalid ? ErrorId : null
            ];

            var described = string.Join(' ', ids.OfType<string>());

            return described.Length > 0
                ? described
                : null;
        }
    }

    private FieldContext Context => new(ControlId, LabelId, DescribedBy, IsInvalid, Disabled, Required);

    protected override void OnParametersSet()
    {
        ListenTo(EditContext);
        _errors = CollectErrors();
    }

    private void ListenTo(EditContext? editContext)
    {
        if (editContext == _listenedTo) return;

        if (_listenedTo is not null) _listenedTo.OnValidationStateChanged -= HandleValidationStateChanged;
        if (editContext is not null) editContext.OnValidationStateChanged += HandleValidationStateChanged;
        _listenedTo = editContext;
    }

    private void HandleValidationStateChanged(object? sender, ValidationStateChangedEventArgs args)
    {
        _errors = CollectErrors();
        StateHasChanged();
    }

    // The stated error first, then the validator's messages, each once
    private string[] CollectErrors()
    {
        string[] stated = Error is null
            ? []
            : [Error];

        return
        [
            .. stated
                .Concat(ValidationMessages())
                .Distinct()
        ];
    }

    private IEnumerable<string> ValidationMessages() =>
        EditContext is not null && For is not null
            ? EditContext.GetValidationMessages(FieldIdentifier.Create(For))
            : [];

    public void Dispose()
    {
        if (_listenedTo is not null) _listenedTo.OnValidationStateChanged -= HandleValidationStateChanged;
    }
}
