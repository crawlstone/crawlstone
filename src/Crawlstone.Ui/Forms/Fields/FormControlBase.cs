using System.Linq.Expressions;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Crawlstone.Ui.Forms.Fields;

/// <summary>
/// The base of every form control: inside a FormField it takes the field's id, description, state and requirement.
/// </summary>
public abstract class FormControlBase : UiComponentBase
{
    /// <summary>
    /// The id a label's <c>for</c> names outside a FormField; inside one the field's id wins.
    /// </summary>
    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Marks the value as wrong; inside a FormField an error marks it too.
    /// </summary>
    [Parameter]
    public bool Invalid { get; set; }

    [CascadingParameter]
    protected FieldContext? Field { get; set; }

    [CascadingParameter]
    private EditContext? EditContext { get; set; }

    protected string ControlId => Field?.ControlId ?? Id ?? OwnId;

    protected bool IsDisabled => Disabled || Field is { Disabled: true };

    protected bool IsRequired => Field is { Required: true };

    protected string? DescribedBy => Field?.DescribedBy;

    // A valid control carries no aria-invalid at all, so a screen reader says nothing about it
    protected string? InvalidValue =>
        Invalid || Field is { Invalid: true }
            ? "true"
            : null;

    protected string? RequiredValue =>
        IsRequired
            ? "true"
            : null;

    private string OwnId => field ??= ElementIds.Next("control");

    /// <summary>
    /// Tells the cascading EditContext, if any, that the bound field changed, so it validates it.
    /// </summary>
    protected void NotifyFieldChanged<TValue>(Expression<Func<TValue>>? valueExpression)
    {
        if (EditContext is null || valueExpression is null) return;

        EditContext.NotifyFieldChanged(FieldIdentifier.Create(valueExpression));
    }
}
