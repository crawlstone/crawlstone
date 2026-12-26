using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.Fields;

/// <summary>
/// The base of a form control with a value that <c>@bind-Value</c> keeps in sync with its parent.
/// </summary>
public abstract class FormValueControlBase<TValue> : FormControlBase
{
    [Parameter]
    public TValue? Value { get; set; }

    [Parameter]
    public EventCallback<TValue> ValueChanged { get; set; }

    /// <summary>
    /// The bound field, which <c>@bind-Value</c> sets, so a cascading EditContext validates it.
    /// </summary>
    [Parameter]
    public Expression<Func<TValue>>? ValueExpression { get; set; }

    // The control sets its own value first, so it also works unbound
    protected async Task ChangeValueAsync(TValue value)
    {
        if (EqualityComparer<TValue>.Default.Equals(value, Value)) return;

        Value = value;
        await ValueChanged.InvokeAsync(value);
    }

    // Checked again with every letter once it is wrong, and never on leaving: a message that goes then moves the button
    protected async Task TypeValueAsync(TValue value)
    {
        await ChangeValueAsync(value);
        if (InvalidValue is not null) NotifyValueCommitted();
    }

    protected void NotifyValueCommitted() => NotifyFieldChanged(ValueExpression);
}
