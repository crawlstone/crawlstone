using System.Globalization;
using Microsoft.AspNetCore.Components;
using Flint.Components.Ui.Primitives;

namespace Flint.Components.Ui.Forms;

/// <summary>
/// A choice of one item from a short list, as the browser's own select styled like the other fields. Further
/// attributes land on the <c>select</c>, the class on its wrapper.
/// </summary>
public partial class Select<TValue>
{
    private ElementReference _control;

    [Parameter, EditorRequired]
    public IReadOnlyList<TValue> Items { get; set; } = [];

    /// <summary>The text an item shows; its <c>ToString()</c> by default.</summary>
    [Parameter]
    public Func<TValue, string> ItemText { get; set; } = item => item?.ToString() ?? "";

    /// <summary>A prompt ("Choose a district") shown while the value is none of the items, never a choice.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    private int SelectedIndex
    {
        get
        {
            for (var index = 0; index < Items.Count; index++)
            {
                if (EqualityComparer<TValue>.Default.Equals(Items[index], Value)) return index;
            }

            return -1;
        }
    }

    private bool ShowsPlaceholder => Placeholder is not null && SelectedIndex < 0;

    // Options carry their index, so any item type round-trips through the browser's string values
    private string SelectedOption =>
        SelectedIndex is var index and >= 0
            ? OptionValue(index)
            : "";

    /// <summary>
    /// Moves focus to the select, as a page does whose focused control went away; before the select's first render
    /// it does nothing, so a page calls it once the render that shows the select is done.
    /// </summary>
    public ValueTask FocusAsync() => _control.FocusIfRenderedAsync();

    private async Task HandleChangeAsync(ChangeEventArgs args)
    {
        var index = Convert.ToInt32(args.Value, CultureInfo.InvariantCulture);

        await ChangeValueAsync(Items[index]);
        NotifyValueCommitted();
    }

    private static string OptionValue(int index) => index.ToString(CultureInfo.InvariantCulture);
}
