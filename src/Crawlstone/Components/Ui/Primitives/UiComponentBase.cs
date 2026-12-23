using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// The base of every UI component: a class and any further attributes land on its root element.
/// </summary>
public abstract class UiComponentBase : ComponentBase
{
    /// <summary>Classes added to the root element after the component's own.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Attributes the component does not declare, such as <c>aria-*</c>, <c>data-*</c> or <c>title</c>, all lowercase;
    /// a name with a capital letter throws, since it is a misspelled parameter rather than an HTML attribute.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    public override Task SetParametersAsync(ParameterView parameters)
    {
        parameters.SetParameterProperties(this);
        EnsureNoMisspelledParameter();
        return base.SetParametersAsync(ParameterView.Empty);
    }

    protected string ClassNames(string componentClass) =>
        string.IsNullOrWhiteSpace(Class)
            ? componentClass
            : $"{componentClass} {Class}";

    // HTML attribute names are lowercase, so "Varient" captured here would land on the element unnoticed
    private void EnsureNoMisspelledParameter()
    {
        var misspelled = AdditionalAttributes?.Keys.FirstOrDefault(name => name.Any(char.IsUpper));
        if (misspelled is null) return;

        throw new InvalidOperationException(
            $"{GetType().Name} has no parameter '{misspelled}'; attributes it passes on are lowercase.");
    }
}
