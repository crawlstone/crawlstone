using Flint.Components.Ui.Foundations;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Components.Shell.Theming;

/// <summary>Steps through the themes: the system's, light, dark. The browser keeps the choice.</summary>
public partial class ThemeButton
{
    public const string ModulePath = "./js/theme.js";

    private Theme _current;

    [CascadingParameter]
    private Theme Initial { get; set; }

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    private IconName CurrentIcon =>
        _current switch
        {
            Theme.Light => IconName.Sun,
            Theme.Dark => IconName.Moon,
            _ => IconName.Monitor
        };

    private string CurrentLabel =>
        _current switch
        {
            Theme.Light => "Switch to the dark theme",
            Theme.Dark => "Switch to the system theme",
            _ => "Switch to the light theme"
        };

    protected override void OnInitialized() => _current = Initial;

    private async Task SwitchAsync()
    {
        _current = _current.Next();

        try
        {
            await using var module = await Js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            await module.InvokeVoidAsync("setTheme", _current.DataTheme);
        }
        catch (JSDisconnectedException)
        {
            // The page left with its circuit, so there is nothing to show the theme on
        }
    }
}
