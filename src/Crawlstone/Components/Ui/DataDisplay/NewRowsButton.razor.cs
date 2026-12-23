using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>Offers the rows a table is missing: "Show 12 new requests". It stands where it moves no row.</summary>
public partial class NewRowsButton
{
    /// <summary>From here on the button says "more than", and nobody needs to count further.</summary>
    public const int MaxCounted = 100;

    [Parameter, EditorRequired]
    public int Count { get; set; }

    /// <summary>What one row is ("request").</summary>
    [Parameter, EditorRequired]
    public string One { get; set; } = "";

    /// <summary>What several rows are ("requests").</summary>
    [Parameter, EditorRequired]
    public string Many { get; set; } = "";

    [Parameter]
    public EventCallback OnShow { get; set; }

    private string Text =>
        Count switch
        {
            1 => $"Show 1 new {One}",
            < MaxCounted => $"Show {Count.ToString(CultureInfo.CurrentCulture)} new {Many}",
            _ => $"Show more than {MaxCounted - 1} new {Many}"
        };
}
