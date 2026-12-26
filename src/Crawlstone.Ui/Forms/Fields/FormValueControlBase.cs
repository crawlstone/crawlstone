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

    // A changed cascade brings the parent's last parameters again, whose value is older than what was typed since
    public override Task SetParametersAsync(ParameterView parameters)
    {
        var (expression, typed) = (ValueExpression, Value);
        parameters.SetParameterProperties(this);

        // Each render of a parent makes a new expression
        if (expression is not null && ReferenceEquals(expression, ValueExpression)) Value = typed;

        return base.SetParametersAsync(ParameterView.Empty);
    }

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
